package com.aerogate.vpn.service

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.net.VpnService
import android.os.Build
import android.os.ParcelFileDescriptor
import com.aerogate.vpn.MainActivity
import com.aerogate.vpn.i18n.AppStrings
import com.aerogate.vpn.model.COUNTRY_MAP
import com.aerogate.vpn.model.VpnNode
import com.aerogate.vpn.model.VpnRuntimeSnapshot
import com.aerogate.vpn.model.VpnRuntimeStore
import com.aerogate.vpn.model.VpnStatus
import com.aerogate.vpn.xray.XrayConfigBuilder
import hev.htproxy.TProxyService
import libv2ray.CoreCallbackHandler
import libv2ray.CoreController
import libv2ray.Libv2ray
import org.json.JSONObject
import java.io.File
import java.net.ServerSocket
import java.util.concurrent.atomic.AtomicBoolean

/**
 * Production-grade Android VpnService powered by official Go Xray-core (libv2ray.aar)
 * + native hev-socks5-tunnel (lwIP + mapdns). Supports VLESS/REALITY, Trojan, VMess,
 * Shadowsocks, SOCKS5, and HTTP outbounds with full system-wide IPv4+IPv6 routing.
 */
class AeroGateVpnService : VpnService() {

    private var tunInterface: ParcelFileDescriptor? = null
    private var coreController: CoreController? = null
    private var statsThread: Thread? = null
    private val running = AtomicBoolean(false)

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        when (intent?.action) {
            ACTION_DISCONNECT -> {
                stopVpnTunnel()
                stopSelf()
                return START_NOT_STICKY
            }
            ACTION_CONNECT -> {
                val nodeJson = intent.getStringExtra(EXTRA_NODE_JSON)
                val node = nodeJson?.let { runCatching { VpnNode.fromJson(JSONObject(it)) }.getOrNull() }
                if (node == null) {
                    VpnRuntimeStore.update {
                        it.copy(status = VpnStatus.ERROR, errorMessage = "Invalid node configuration")
                    }
                    stopSelf()
                    return START_NOT_STICKY
                }
                startVpnTunnel(node)
                return START_STICKY
            }
        }
        return START_NOT_STICKY
    }

    private fun startVpnTunnel(node: VpnNode) {
        stopVpnTunnel()

        VpnRuntimeStore.update {
            VpnRuntimeSnapshot(status = VpnStatus.CONNECTING, activeNode = node)
        }

        try {
            val strings = AppStrings.forContext(this)
            ensureNotificationChannel()
            val notif = buildNotification(node, strings.notifConnecting)
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE) {
                startForeground(NOTIF_ID, notif, ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE)
            } else {
                startForeground(NOTIF_ID, notif)
            }

            // 1. Initialize Xray-core environment & allocate free loopback SOCKS5 port
            Libv2ray.initCoreEnv(filesDir.absolutePath, "")
            val socksPort = allocateFreePort()
            val selectedDns = getSharedPreferences("aerogate_xray_prefs_v2", Context.MODE_PRIVATE)
                .getString("dns_server", "1.1.1.1") ?: "1.1.1.1"
            val xrayConfig = XrayConfigBuilder.buildXrayConfigJson(node, socksPort, selectedDns)
                ?: throw IllegalStateException("Failed to build ${node.protocol.displayName} config")

            // 2. Start native Go Xray-core outbound engine
            val controller = Libv2ray.newCoreController(object : CoreCallbackHandler {
                override fun onEmitStatus(p0: Long, p1: String?): Long = 0L
                override fun shutdown(): Long = 0L
                override fun startup(): Long = 0L
            })
            controller.startLoop(xrayConfig, 0)
            coreController = controller

            // 3. Establish non-blocking Android TUN (IPv4 + IPv6 + Fake-IP mapdns)
            val builder = Builder()
                .setSession("AeroGate Xray (${node.country})")
                .setBlocking(false)
                .setMtu(8500)
                .addAddress("198.18.0.1", 32)
                .addRoute("0.0.0.0", 0)
                .addAddress("fc00::1", 128)
                .addRoute("::", 0)
                .addDnsServer("198.18.0.2")

            // Exclude our own app process so Xray-core outbound sockets bypass tun0 directly
            runCatching { builder.addDisallowedApplication(packageName) }

            val pfd = builder.establish()
                ?: throw IllegalStateException("OS refused to establish VPN interface.")
            tunInterface = pfd

            // 4. Bridge tun0 -> Xray-core SOCKS5 inbound via native hev-socks5-tunnel
            val configFile = File(cacheDir, "hev-tproxy.yml")
            val yaml = """
                misc:
                  task-stack-size: 81920
                  connect-timeout: 10000
                  tcp-read-write-timeout: 120000
                  udp-read-write-timeout: 30000

                tunnel:
                  mtu: 8500
                  icmp: 'reply'

                socks5:
                  port: $socksPort
                  address: '127.0.0.1'
                  domain-address-type: 'unspec'
                  udp: 'udp'

                mapdns:
                  address: 198.18.0.2
                  port: 53
                  network: 100.64.0.0
                  netmask: 255.192.0.0
                  cache-size: 10000
            """.trimIndent()
            configFile.writeText(yaml)

            val started = TProxyService.TProxyStartService(configFile.absolutePath, pfd.fd)
            if (!started) {
                throw IllegalStateException("Failed to start tun2socks.")
            }

            running.set(true)
            startStatsLoop()

            val startedAt = System.currentTimeMillis()
            VpnRuntimeStore.update {
                VpnRuntimeSnapshot(
                    status = VpnStatus.CONNECTED,
                    activeNode = node,
                    localSocksPort = socksPort,
                    connectedSinceMs = startedAt
                )
            }

            val nm = getSystemService(NotificationManager::class.java)
            nm?.notify(NOTIF_ID, buildNotification(node, "${node.protocol.displayName} · Xray-core"))
        } catch (e: Exception) {
            stopVpnTunnel()
            VpnRuntimeStore.update {
                VpnRuntimeSnapshot(
                    status = VpnStatus.ERROR,
                    errorMessage = e.message ?: "Failed to start Xray VPN"
                )
            }
            stopSelf()
        }
    }

    private fun allocateFreePort(): Int = ServerSocket(0).use { it.localPort }

    private fun startStatsLoop() {
        statsThread = Thread({
            while (running.get()) {
                try {
                    Thread.sleep(1000)
                } catch (_: InterruptedException) {
                    break
                }
                if (!running.get()) break
                val stats = runCatching { TProxyService.TProxyGetStats() }.getOrNull()
                if (stats != null && stats.size >= 4) {
                    VpnRuntimeStore.update { cur ->
                        if (cur.status == VpnStatus.CONNECTED) {
                            cur.copy(txBytes = stats[1], rxBytes = stats[3])
                        } else cur
                    }
                }
            }
        }, "AeroGate-Stats").apply {
            isDaemon = true
            start()
        }
    }

    private fun stopVpnTunnel() {
        running.set(false)
        runCatching { statsThread?.interrupt() }
        statsThread = null
        runCatching {
            if (TProxyService.TProxyIsRunning()) {
                TProxyService.TProxyStopService()
            }
        }
        runCatching {
            if (coreController?.isRunning == true) {
                coreController?.stopLoop()
            }
        }
        coreController = null
        runCatching { tunInterface?.close() }
        tunInterface = null
        stopForeground(STOP_FOREGROUND_REMOVE)
        VpnRuntimeStore.update { VpnRuntimeSnapshot(status = VpnStatus.DISCONNECTED) }
    }

    override fun onRevoke() {
        stopVpnTunnel()
        stopSelf()
        super.onRevoke()
    }

    override fun onDestroy() {
        stopVpnTunnel()
        super.onDestroy()
    }

    private fun ensureNotificationChannel() {
        val nm = getSystemService(NotificationManager::class.java) ?: return
        val channel = NotificationChannel(
            CHANNEL_ID,
            "AeroGate Xray VPN",
            NotificationManager.IMPORTANCE_LOW
        ).apply {
            description = "Shows AeroGate Xray VPN connection status"
        }
        nm.createNotificationChannel(channel)
    }

    private fun buildNotification(node: VpnNode, detail: String): Notification {
        val strings = AppStrings.forContext(this)
        val country = COUNTRY_MAP[node.country]
        val cName = strings.countryNames[node.country] ?: country?.nameEn ?: node.country
        val title = "AeroGate VPN · ${country?.flag ?: ""} $cName"

        val openIntent = PendingIntent.getActivity(
            this,
            0,
            Intent(this, MainActivity::class.java),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )

        val disconnectIntent = PendingIntent.getService(
            this,
            1,
            Intent(this, AeroGateVpnService::class.java).setAction(ACTION_DISCONNECT),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )

        return Notification.Builder(this, CHANNEL_ID)
            .setContentTitle(title)
            .setContentText(detail)
            .setSmallIcon(android.R.drawable.ic_lock_lock)
            .setOngoing(true)
            .setContentIntent(openIntent)
            .addAction(
                Notification.Action.Builder(null, strings.notifDisconnectAction, disconnectIntent).build()
            )
            .build()
    }

    companion object {
        const val ACTION_CONNECT = "com.aerogate.vpn.ACTION_CONNECT"
        const val ACTION_DISCONNECT = "com.aerogate.vpn.ACTION_DISCONNECT"
        const val EXTRA_NODE_JSON = "extra_node_json"
        private const val CHANNEL_ID = "aerogate_xray_vpn_channel"
        private const val NOTIF_ID = 4201

        fun startConnect(context: Context, node: VpnNode) {
            val intent = Intent(context, AeroGateVpnService::class.java).apply {
                action = ACTION_CONNECT
                putExtra(EXTRA_NODE_JSON, node.toJson().toString())
            }
            context.startForegroundService(intent)
        }

        fun disconnect(context: Context) {
            val intent = Intent(context, AeroGateVpnService::class.java).apply {
                action = ACTION_DISCONNECT
            }
            context.startService(intent)
        }
    }
}
