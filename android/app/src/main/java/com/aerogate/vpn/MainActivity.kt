package com.aerogate.vpn

import android.Manifest
import android.app.Activity
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.VpnService
import android.os.Build
import android.os.Bundle
import android.widget.Toast
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.animateColorAsState
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.darkColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateMapOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.ContextCompat
import com.aerogate.vpn.data.CountryPingSummary
import com.aerogate.vpn.data.XrayRepository
import com.aerogate.vpn.model.COUNTRY_MAP
import com.aerogate.vpn.model.CountryInfo
import com.aerogate.vpn.model.IpCheckResult
import com.aerogate.vpn.model.SUPPORTED_COUNTRIES
import com.aerogate.vpn.model.VpnNode
import com.aerogate.vpn.model.VpnRuntimeStore
import com.aerogate.vpn.model.VpnStatus
import com.aerogate.vpn.service.AeroGateVpnService
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

private val AeroDarkColors = darkColorScheme(
    primary = Color(0xFF38BDF8),
    onPrimary = Color(0xFF06131F),
    secondary = Color(0xFF22C55E),
    background = Color(0xFF090F1E),
    surface = Color(0xFF111A2E),
    surfaceVariant = Color(0xFF1A2742),
    onBackground = Color(0xFFF1F5F9),
    onSurface = Color(0xFFF1F5F9),
    onSurfaceVariant = Color(0xFF94A3B8)
)

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge(
            statusBarStyle = SystemBarStyle.dark(android.graphics.Color.TRANSPARENT),
            navigationBarStyle = SystemBarStyle.dark(android.graphics.Color.TRANSPARENT)
        )
        setContent {
            MaterialTheme(colorScheme = AeroDarkColors) {
                AeroGateScreen()
            }
        }
    }
}

@Composable
private fun AeroGateScreen() {
    val context = LocalContext.current
    val repo = remember { XrayRepository(context.applicationContext) }
    val scope = rememberCoroutineScope()
    val runtime by VpnRuntimeStore.state.collectAsState()

    var selectedCountry by remember { mutableStateOf("JP") }
    var isScanningPings by remember { mutableStateOf(false) }
    val countryPings = remember { mutableStateMapOf<String, CountryPingSummary>() }

    // Instant 0ms local UI feedback states
    var localConnectingCountry by remember { mutableStateOf<String?>(null) }
    var connectingStep by remember { mutableStateOf("") }
    var statusNotice by remember { mutableStateOf<String?>(null) }
    var connectJob by remember { mutableStateOf<Job?>(null) }
    var pendingNodeForVpnPerm by remember { mutableStateOf<VpnNode?>(null) }
    var excludedIdsForCountry by remember { mutableStateOf(Pair("", emptySet<String>())) }

    // Live IP check & clock
    var isCheckingIp by remember { mutableStateOf(false) }
    var ipResult by remember { mutableStateOf<IpCheckResult?>(null) }
    var nowMs by remember { mutableLongStateOf(System.currentTimeMillis()) }

    // Dialogs
    var showAddConfigDialog by remember { mutableStateOf(false) }
    var showSettingsDialog by remember { mutableStateOf(false) }
    var customNodes by remember { mutableStateOf(repo.getCustomNodes()) }
    val xrayVersion = remember { repo.getXrayVersion() }

    val notifPermLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { }

    val vpnPermLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.StartActivityForResult()
    ) { res ->
        val pending = pendingNodeForVpnPerm
        pendingNodeForVpnPerm = null
        if (res.resultCode == Activity.RESULT_OK && pending != null) {
            AeroGateVpnService.startConnect(context, pending)
        } else {
            localConnectingCountry = null
            connectingStep = ""
            statusNotice = "Bạn cần cấp quyền VPN để AeroGate hoạt động."
        }
    }

    fun launchServiceWithPermissionCheck(node: VpnNode) {
        val prep = VpnService.prepare(context)
        if (prep != null) {
            pendingNodeForVpnPerm = node
            vpnPermLauncher.launch(prep)
        } else {
            AeroGateVpnService.startConnect(context, node)
        }
    }

    fun triggerPingSweep(force: Boolean = false) {
        if (isScanningPings) return
        isScanningPings = true
        scope.launch {
            try {
                val results = repo.measureAllCountriesBestPing(forceRefresh = force)
                results.forEach { (code, summary) -> countryPings[code] = summary }
                if (runtime.status == VpnStatus.DISCONNECTED && localConnectingCountry == null) {
                    val fastest = results.values
                        .filter { it.bestPingMs != null }
                        .minByOrNull { it.bestPingMs ?: Int.MAX_VALUE }
                    if (fastest != null && countryPings[selectedCountry]?.bestPingMs == null) {
                        selectedCountry = fastest.countryCode
                    }
                }
            } finally {
                isScanningPings = false
            }
        }
    }

    fun connectToCountry(countryCode: String, rotateCurrent: Boolean = false) {
        selectedCountry = countryCode
        val currentExclude = if (rotateCurrent && excludedIdsForCountry.first == countryCode) {
            val curId = runtime.activeNode?.id
            if (curId != null) excludedIdsForCountry.second + curId else excludedIdsForCountry.second
        } else if (rotateCurrent) {
            runtime.activeNode?.id?.let { setOf(it) } ?: emptySet()
        } else {
            emptySet()
        }
        excludedIdsForCountry = countryCode to currentExclude

        // Instant 0ms UI feedback BEFORE launching coroutine
        connectJob?.cancel()
        localConnectingCountry = countryCode
        connectingStep = "Đang tìm node ${COUNTRY_MAP[countryCode]?.nameVi ?: countryCode} nhanh nhất..."
        statusNotice = null
        ipResult = null

        if (runtime.status == VpnStatus.CONNECTED || runtime.status == VpnStatus.CONNECTING) {
            AeroGateVpnService.disconnect(context)
        }

        connectJob = scope.launch {
            try {
                val winner = repo.findFastestWorkingNode(
                    countryCode = countryCode,
                    excludeIds = currentExclude,
                    onProgress = { msg -> connectingStep = msg }
                )
                if (winner == null) {
                    localConnectingCountry = null
                    connectingStep = ""
                    statusNotice = "Không tìm thấy node ${COUNTRY_MAP[countryCode]?.nameVi ?: countryCode} phản hồi. Hãy thử bấm Đo lại ping hoặc thêm config riêng."
                    return@launch
                }
                connectingStep = "Đang mở đường hầm Xray (${winner.protocol.displayName} · ${winner.latencyMs}ms)..."
                launchServiceWithPermissionCheck(winner)
            } catch (_: CancellationException) {
                // Switched country or cancelled cleanly
            } catch (e: Exception) {
                localConnectingCountry = null
                connectingStep = ""
                statusNotice = "Lỗi kết nối: ${e.message}"
            }
        }
    }

    fun disconnectAll() {
        connectJob?.cancel()
        connectJob = null
        localConnectingCountry = null
        connectingStep = ""
        statusNotice = null
        ipResult = null
        AeroGateVpnService.disconnect(context)
    }

    // Clear localConnectingCountry once runtime settles to CONNECTED or ERROR
    LaunchedEffect(runtime.status, runtime.activeNode?.id) {
        if (runtime.status == VpnStatus.CONNECTED) {
            localConnectingCountry = null
            connectingStep = ""
            runtime.activeNode?.country?.let { selectedCountry = it }
        } else if (runtime.status == VpnStatus.ERROR) {
            localConnectingCountry = null
            connectingStep = ""
            statusNotice = runtime.errorMessage
        }
    }

    // Request notification permission on Android 13+ and kick off initial near->far ping sweep
    LaunchedEffect(Unit) {
        repo.ensureXrayEnv()
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            val granted = ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) ==
                PackageManager.PERMISSION_GRANTED
            if (!granted) notifPermLauncher.launch(Manifest.permission.POST_NOTIFICATIONS)
        }
        triggerPingSweep(force = false)
    }

    // Live timer while connected
    LaunchedEffect(runtime.status) {
        while (runtime.status == VpnStatus.CONNECTED) {
            nowMs = System.currentTimeMillis()
            delay(1000)
        }
    }

    // Sort 7 countries strictly near -> far by bestPingMs
    val sortedCountries = remember(countryPings.toMap()) {
        SUPPORTED_COUNTRIES.sortedWith(
            compareBy<CountryInfo> { countryPings[it.code]?.bestPingMs ?: Int.MAX_VALUE }
                .thenBy { SUPPORTED_COUNTRIES.indexOf(it) }
        )
    }

    val isBusyConnecting = localConnectingCountry != null || runtime.status == VpnStatus.CONNECTING
    val isConnected = runtime.status == VpnStatus.CONNECTED && localConnectingCountry == null

    Surface(
        modifier = Modifier.fillMaxSize(),
        color = MaterialTheme.colorScheme.background
    ) {
        Column(modifier = Modifier.fillMaxSize()) {
            // Top Bar with statusBarsPadding for Android 15/16 edge-to-edge
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(Color(0xFF0D1528))
                    .statusBarsPadding()
                    .padding(horizontal = 16.dp, vertical = 12.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.SpaceBetween
            ) {
                Column(modifier = Modifier.weight(1f).padding(end = 8.dp)) {
                    Text(
                        text = "AeroGate VPN",
                        fontSize = 20.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFFF8FAFC),
                        maxLines = 1
                    )
                    val shortVer = remember(xrayVersion) {
                        Regex("""v?\d+\.\d+\.\d+""").find(xrayVersion)?.value ?: "26.12.31"
                    }
                    Text(
                        text = "Xray $shortVer · VLESS / Trojan / SS",
                        fontSize = 11.sp,
                        color = Color(0xFF38BDF8),
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
                Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                    OutlinedButton(
                        onClick = { showAddConfigDialog = true },
                        contentPadding = PaddingValues(horizontal = 10.dp, vertical = 6.dp),
                        shape = RoundedCornerShape(10.dp),
                        border = BorderStroke(1.dp, Color(0xFF334155))
                    ) {
                        Text("+ Config", fontSize = 12.sp, color = Color(0xFF38BDF8), maxLines = 1)
                    }
                    OutlinedButton(
                        onClick = {
                            customNodes = repo.getCustomNodes()
                            showSettingsDialog = true
                        },
                        contentPadding = PaddingValues(horizontal = 10.dp, vertical = 6.dp),
                        shape = RoundedCornerShape(10.dp),
                        border = BorderStroke(1.dp, Color(0xFF334155))
                    ) {
                        Text("⚙", fontSize = 14.sp, color = Color(0xFFCBD5E1), maxLines = 1)
                    }
                }
            }

            LazyColumn(
                modifier = Modifier
                    .fillMaxSize()
                    .navigationBarsPadding(),
                contentPadding = PaddingValues(horizontal = 16.dp, vertical = 14.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                // Hero Connection Card
                item {
                    HeroConnectionCard(
                        isConnected = isConnected,
                        isConnecting = isBusyConnecting,
                        selectedCountry = COUNTRY_MAP[localConnectingCountry ?: runtime.activeNode?.country ?: selectedCountry]
                            ?: SUPPORTED_COUNTRIES.first(),
                        activeNode = runtime.activeNode,
                        connectingStep = connectingStep,
                        txBytes = runtime.txBytes,
                        rxBytes = runtime.rxBytes,
                        elapsedSec = if (isConnected && runtime.connectedSinceMs > 0) {
                            ((nowMs - runtime.connectedSinceMs) / 1000L).coerceAtLeast(0L)
                        } else 0L,
                        statusNotice = statusNotice,
                        ipResult = ipResult,
                        isCheckingIp = isCheckingIp,
                        onPowerClick = {
                            if (isConnected || isBusyConnecting) {
                                disconnectAll()
                            } else {
                                connectToCountry(selectedCountry, rotateCurrent = false)
                            }
                        },
                        onSwitchNode = {
                            val code = runtime.activeNode?.country ?: selectedCountry
                            connectToCountry(code, rotateCurrent = true)
                        },
                        onCheckIp = {
                            if (!isCheckingIp) {
                                isCheckingIp = true
                                scope.launch {
                                    try {
                                        ipResult = repo.checkCurrentIp(if (isConnected) runtime.localSocksPort else 0)
                                        if (ipResult == null) {
                                            statusNotice = "Không kiểm tra được IP hiện tại."
                                        }
                                    } finally {
                                        isCheckingIp = false
                                    }
                                }
                            }
                        }
                    )
                }

                // Section Header: 7 Countries (Near -> Far)
                item {
                    Row(
                        modifier = Modifier
                            .fillMaxWidth()
                            .padding(top = 4.dp),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.SpaceBetween
                    ) {
                        Column(modifier = Modifier.weight(1f).padding(end = 8.dp)) {
                            Text(
                                text = "Chọn quốc gia (Ping gần → xa)",
                                fontSize = 15.sp,
                                fontWeight = FontWeight.SemiBold,
                                color = Color(0xFFF1F5F9),
                                maxLines = 1,
                                overflow = TextOverflow.Ellipsis
                            )
                            Text(
                                text = "Chạm quốc gia để tự chọn node nhanh nhất",
                                fontSize = 11.sp,
                                color = Color(0xFF94A3B8),
                                maxLines = 1,
                                overflow = TextOverflow.Ellipsis
                            )
                        }
                        TextButton(
                            onClick = { triggerPingSweep(force = true) },
                            enabled = !isScanningPings,
                            contentPadding = PaddingValues(horizontal = 8.dp, vertical = 4.dp)
                        ) {
                            if (isScanningPings) {
                                CircularProgressIndicator(
                                    modifier = Modifier.size(14.dp),
                                    strokeWidth = 2.dp,
                                    color = Color(0xFF38BDF8)
                                )
                                Spacer(Modifier.width(6.dp))
                                Text("Đang đo...", fontSize = 12.sp, color = Color(0xFF38BDF8), maxLines = 1)
                            } else {
                                Text("⟳ Đo ping", fontSize = 12.sp, color = Color(0xFF38BDF8), maxLines = 1)
                            }
                        }
                    }
                }

                // 7 Country Rows (strictly clean country list, near -> far)
                items(sortedCountries, key = { it.code }) { country ->
                    val summary = countryPings[country.code]
                    val isThisConnected = isConnected && runtime.activeNode?.country == country.code
                    val isThisConnecting = isBusyConnecting && (localConnectingCountry == country.code || runtime.activeNode?.country == country.code)
                    val isSelected = selectedCountry == country.code

                    CountryRowCard(
                        country = country,
                        summary = summary,
                        isSelected = isSelected,
                        isConnected = isThisConnected,
                        isConnecting = isThisConnecting,
                        isScanning = isScanningPings && summary == null,
                        onClick = {
                            if (isThisConnected) {
                                // Already connected to this country; allow quick node switch or keep
                                Toast.makeText(
                                    context,
                                    "Đang kết nối ${country.nameVi}. Nhấn 'Đổi node' để đổi IP khác hoặc nút nguồn để ngắt.",
                                    Toast.LENGTH_SHORT
                                ).show()
                            } else {
                                connectToCountry(country.code, rotateCurrent = false)
                            }
                        }
                    )
                }

                item {
                    Spacer(Modifier.height(12.dp))
                }
            }
        }
    }

    if (showAddConfigDialog) {
        AddConfigDialog(
            initialCountry = selectedCountry,
            onDismiss = { showAddConfigDialog = false },
            onSave = { rawInput, code ->
                scope.launch {
                    val (added, msg) = repo.addCustomInput(rawInput, code)
                    Toast.makeText(context, msg, Toast.LENGTH_LONG).show()
                    if (added > 0) {
                        customNodes = repo.getCustomNodes()
                        showAddConfigDialog = false
                        connectToCountry(code, rotateCurrent = false)
                    }
                }
            }
        )
    }

    if (showSettingsDialog) {
        SettingsDialog(
            xrayVersion = xrayVersion,
            customNodes = customNodes,
            onDelete = { id ->
                repo.deleteCustomNode(id)
                customNodes = repo.getCustomNodes()
            },
            onExportJson = {
                val json = repo.exportCustomNodesJson()
                val cb = context.getSystemService(Context.CLIPBOARD_SERVICE) as ClipboardManager
                cb.setPrimaryClip(ClipData.newPlainText("AeroGate Config JSON", json))
                Toast.makeText(context, "Đã sao chép JSON cấu hình vào bộ nhớ tạm.", Toast.LENGTH_SHORT).show()
            },
            onImportJson = { raw ->
                val (added, msg) = repo.importCustomNodesJson(raw)
                Toast.makeText(context, msg, Toast.LENGTH_LONG).show()
                if (added > 0) {
                    customNodes = repo.getCustomNodes()
                }
            },
            onDismiss = { showSettingsDialog = false }
        )
    }
}

@Composable
private fun HeroConnectionCard(
    isConnected: Boolean,
    isConnecting: Boolean,
    selectedCountry: CountryInfo,
    activeNode: VpnNode?,
    connectingStep: String,
    txBytes: Long,
    rxBytes: Long,
    elapsedSec: Long,
    statusNotice: String?,
    ipResult: IpCheckResult?,
    isCheckingIp: Boolean,
    onPowerClick: () -> Unit,
    onSwitchNode: () -> Unit,
    onCheckIp: () -> Unit
) {
    val ringColor by animateColorAsState(
        targetValue = when {
            isConnected -> Color(0xFF22C55E)
            isConnecting -> Color(0xFFF59E0B)
            else -> Color(0xFF38BDF8)
        },
        label = "ringColor"
    )

    Card(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(20.dp),
        colors = CardDefaults.cardColors(
            containerColor = Color(0xFF111C33),
            contentColor = Color(0xFFF1F5F9)
        ),
        border = BorderStroke(1.dp, if (isConnected) Color(0xFF22C55E).copy(alpha = 0.45f) else Color(0xFF1E293B))
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .background(
                    Brush.verticalGradient(
                        listOf(
                            ringColor.copy(alpha = 0.12f),
                            Color.Transparent
                        )
                    )
                )
                .padding(18.dp),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            // Big Power Button with Custom Canvas Icon (never Unicode tofu)
            Box(
                modifier = Modifier
                    .size(92.dp)
                    .clip(CircleShape)
                    .background(ringColor.copy(alpha = 0.14f))
                    .clickable(onClick = onPowerClick),
                contentAlignment = Alignment.Center
            ) {
                if (isConnecting) {
                    CircularProgressIndicator(
                        modifier = Modifier.size(88.dp),
                        color = ringColor,
                        strokeWidth = 3.5.dp
                    )
                }
                PowerIconCanvas(
                    color = ringColor,
                    size = 38.dp
                )
            }

            Spacer(Modifier.height(12.dp))

            Text(
                text = when {
                    isConnected -> "Đã kết nối · ${selectedCountry.flag} ${selectedCountry.nameVi}"
                    isConnecting -> "Đang kết nối · ${selectedCountry.flag} ${selectedCountry.nameVi}"
                    else -> "Sẵn sàng · ${selectedCountry.flag} ${selectedCountry.nameVi}"
                },
                fontSize = 17.sp,
                fontWeight = FontWeight.Bold,
                color = Color(0xFFF8FAFC)
            )

            Spacer(Modifier.height(4.dp))

            when {
                isConnecting -> {
                    Text(
                        text = connectingStep.ifBlank { "Đang thiết lập đường hầm Xray-core..." },
                        fontSize = 12.sp,
                        color = Color(0xFFFBBF24)
                    )
                }
                isConnected && activeNode != null -> {
                    val steamBadge = if (activeNode.steamOk) " · Steam ✓" else ""
                    Text(
                        text = "${activeNode.protocol.displayName} · ${activeNode.latencyMs}ms$steamBadge · ${formatDuration(elapsedSec)}",
                        fontSize = 12.sp,
                        color = Color(0xFF4ADE80),
                        fontWeight = FontWeight.Medium
                    )
                    Spacer(Modifier.height(8.dp))
                    Row(
                        horizontalArrangement = Arrangement.spacedBy(16.dp),
                        verticalAlignment = Alignment.CenterVertically
                    ) {
                        Text("↑ ${formatBytes(txBytes)}", fontSize = 12.sp, color = Color(0xFF94A3B8))
                        Text("↓ ${formatBytes(rxBytes)}", fontSize = 12.sp, color = Color(0xFF94A3B8))
                    }
                }
                else -> {
                    Text(
                        text = "Chạm nút nguồn hoặc chọn 1 quốc gia bên dưới để kết nối",
                        fontSize = 12.sp,
                        color = Color(0xFF94A3B8)
                    )
                }
            }

            if (ipResult != null) {
                Spacer(Modifier.height(10.dp))
                Surface(
                    shape = RoundedCornerShape(10.dp),
                    color = Color(0xFF0B1324),
                    border = BorderStroke(1.dp, Color(0xFF1E3A5F))
                ) {
                    val loc = listOf(ipResult.city, ipResult.country).filter { it.isNotBlank() }.joinToString(", ")
                    Text(
                        text = "IP: ${ipResult.ip} · $loc (${ipResult.latencyMs}ms)",
                        modifier = Modifier.padding(horizontal = 12.dp, vertical = 6.dp),
                        fontSize = 11.5.sp,
                        color = Color(0xFF7DD3FC),
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }

            if (!statusNotice.isNullOrBlank()) {
                Spacer(Modifier.height(8.dp))
                Text(
                    text = statusNotice,
                    fontSize = 12.sp,
                    color = Color(0xFFFCA5A5)
                )
            }

            if (isConnected) {
                Spacer(Modifier.height(12.dp))
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    OutlinedButton(
                        onClick = onSwitchNode,
                        modifier = Modifier.weight(1f),
                        shape = RoundedCornerShape(12.dp),
                        border = BorderStroke(1.dp, Color(0xFF334155))
                    ) {
                        Text("↻ Đổi node khác", fontSize = 12.5.sp, color = Color(0xFFE2E8F0))
                    }
                    OutlinedButton(
                        onClick = onCheckIp,
                        enabled = !isCheckingIp,
                        modifier = Modifier.weight(1f),
                        shape = RoundedCornerShape(12.dp),
                        border = BorderStroke(1.dp, Color(0xFF334155))
                    ) {
                        Text(
                            text = if (isCheckingIp) "Đang kiểm tra..." else "🌐 Kiểm tra IP",
                            fontSize = 12.5.sp,
                            color = Color(0xFF38BDF8)
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun CountryRowCard(
    country: CountryInfo,
    summary: CountryPingSummary?,
    isSelected: Boolean,
    isConnected: Boolean,
    isConnecting: Boolean,
    isScanning: Boolean,
    onClick: () -> Unit
) {
    val bgColor = when {
        isConnected -> Color(0xFF102A24)
        isConnecting -> Color(0xFF282012)
        isSelected -> Color(0xFF172540)
        else -> Color(0xFF111A2E)
    }
    val borderColor = when {
        isConnected -> Color(0xFF22C55E)
        isConnecting -> Color(0xFFF59E0B)
        isSelected -> Color(0xFF38BDF8)
        else -> Color(0xFF1E293B)
    }

    Card(
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick),
        shape = RoundedCornerShape(15.dp),
        colors = CardDefaults.cardColors(
            containerColor = bgColor,
            contentColor = Color(0xFFF1F5F9)
        ),
        border = BorderStroke(if (isConnected || isConnecting || isSelected) 1.5.dp else 1.dp, borderColor)
    ) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 14.dp, vertical = 13.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            Row(
                verticalAlignment = Alignment.CenterVertically,
                modifier = Modifier.weight(1f)
            ) {
                Text(text = country.flag, fontSize = 26.sp)
                Spacer(Modifier.width(12.dp))
                Column {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Text(
                            text = country.nameVi,
                            fontSize = 15.5.sp,
                            fontWeight = FontWeight.SemiBold,
                            color = Color(0xFFF8FAFC)
                        )
                        Spacer(Modifier.width(6.dp))
                        Text(
                            text = country.code,
                            fontSize = 11.sp,
                            color = Color(0xFF94A3B8)
                        )
                    }
                    val subtext = when {
                        isConnected -> "Đang kết nối qua Xray-core"
                        isConnecting -> "Đang tìm & kết nối node nhanh nhất..."
                        summary != null && summary.aliveCount > 0 -> "${country.cityHint} · ${summary.aliveCount} node sẵn sàng"
                        summary != null -> "${country.cityHint} · Đang làm mới nguồn"
                        else -> country.cityHint
                    }
                    Text(
                        text = subtext,
                        fontSize = 11.5.sp,
                        color = when {
                            isConnected -> Color(0xFF4ADE80)
                            isConnecting -> Color(0xFFFBBF24)
                            else -> Color(0xFF94A3B8)
                        },
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }

            Spacer(Modifier.width(10.dp))

            // Right side: Ping pill or Connecting spinner
            when {
                isConnecting -> {
                    CircularProgressIndicator(
                        modifier = Modifier.size(22.dp),
                        strokeWidth = 2.5.dp,
                        color = Color(0xFFF59E0B)
                    )
                }
                isConnected -> {
                    Surface(
                        shape = RoundedCornerShape(999.dp),
                        color = Color(0xFF22C55E).copy(alpha = 0.2f)
                    ) {
                        Text(
                            text = "ON",
                            modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
                            fontSize = 11.5.sp,
                            fontWeight = FontWeight.Bold,
                            color = Color(0xFF4ADE80)
                        )
                    }
                }
                isScanning -> {
                    Text("...", fontSize = 12.sp, color = Color(0xFF64748B))
                }
                summary?.bestPingMs != null -> {
                    val ms = summary.bestPingMs
                    val pingColor = when {
                        ms <= 120 -> Color(0xFF4ADE80)
                        ms <= 260 -> Color(0xFFFBBF24)
                        else -> Color(0xFFFB7185)
                    }
                    Surface(
                        shape = RoundedCornerShape(999.dp),
                        color = pingColor.copy(alpha = 0.14f)
                    ) {
                        Text(
                            text = "${ms}ms",
                            modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
                            fontSize = 12.sp,
                            fontWeight = FontWeight.SemiBold,
                            color = pingColor
                        )
                    }
                }
                else -> {
                    Text("--", fontSize = 12.sp, color = Color(0xFF64748B))
                }
            }
        }
    }
}

@Composable
private fun PowerIconCanvas(color: Color, size: Dp) {
    Canvas(modifier = Modifier.size(size)) {
        val stroke = Stroke(width = this.size.minDimension * 0.11f, cap = StrokeCap.Round)
        val pad = this.size.minDimension * 0.12f
        val arcSize = Size(this.size.width - pad * 2, this.size.height - pad * 2)
        drawArc(
            color = color,
            startAngle = -55f,
            sweepAngle = 290f,
            useCenter = false,
            topLeft = Offset(pad, pad),
            size = arcSize,
            style = stroke
        )
        drawLine(
            color = color,
            start = Offset(center.x, pad * 0.4f),
            end = Offset(center.x, center.y * 0.95f),
            strokeWidth = stroke.width,
            cap = StrokeCap.Round
        )
    }
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
private fun AddConfigDialog(
    initialCountry: String,
    onDismiss: () -> Unit,
    onSave: (String, String) -> Unit
) {
    var chosenCountry by remember { mutableStateOf(initialCountry) }
    var rawText by remember { mutableStateOf("") }

    AlertDialog(
        onDismissRequest = onDismiss,
        containerColor = Color(0xFF111A2E),
        titleContentColor = Color(0xFFF8FAFC),
        textContentColor = Color(0xFFCBD5E1),
        title = { Text("Thêm cấu hình Xray riêng", fontWeight = FontWeight.Bold) },
        text = {
            Column(
                modifier = Modifier.verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Text("Chọn quốc gia gắn nhãn:", fontSize = 12.sp, color = Color(0xFF94A3B8))
                FlowRow(
                    horizontalArrangement = Arrangement.spacedBy(6.dp),
                    verticalArrangement = Arrangement.spacedBy(4.dp)
                ) {
                    SUPPORTED_COUNTRIES.forEach { c ->
                        FilterChip(
                            selected = chosenCountry == c.code,
                            onClick = { chosenCountry = c.code },
                            label = { Text("${c.flag} ${c.code}", fontSize = 12.sp) }
                        )
                    }
                }
                OutlinedTextField(
                    value = rawText,
                    onValueChange = { rawText = it },
                    label = { Text("Link vless://, trojan://, vmess://, ss:// hoặc URL Sub") },
                    minLines = 3,
                    maxLines = 6,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        },
        confirmButton = {
            Button(
                onClick = { onSave(rawText, chosenCountry) },
                colors = ButtonDefaults.buttonColors(containerColor = Color(0xFF38BDF8))
            ) {
                Text("Lưu & kết nối", color = Color(0xFF06131F), fontWeight = FontWeight.SemiBold)
            }
        },
        dismissButton = {
            TextButton(onClick = onDismiss) { Text("Hủy") }
        }
    )
}

@Composable
private fun SettingsDialog(
    xrayVersion: String,
    customNodes: List<VpnNode>,
    onDelete: (String) -> Unit,
    onExportJson: () -> Unit,
    onImportJson: (String) -> Unit,
    onDismiss: () -> Unit
) {
    var importText by remember { mutableStateOf("") }
    var showImportBox by remember { mutableStateOf(false) }

    AlertDialog(
        onDismissRequest = onDismiss,
        containerColor = Color(0xFF111A2E),
        titleContentColor = Color(0xFFF8FAFC),
        textContentColor = Color(0xFFCBD5E1),
        title = { Text("Cài đặt & Cấu hình riêng", fontWeight = FontWeight.Bold) },
        text = {
            Column(
                modifier = Modifier
                    .heightIn(max = 380.dp)
                    .verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Text(
                    text = "Lõi VPN: Xray-core $xrayVersion + hev-socks5-tunnel (chặn QUIC UDP/443 tự động, hỗ trợ Steam & cổng nạp quốc tế).",
                    fontSize = 12.sp,
                    color = Color(0xFF94A3B8)
                )

                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    OutlinedButton(onClick = onExportJson, modifier = Modifier.weight(1f)) {
                        Text("Xuất JSON", fontSize = 12.sp)
                    }
                    OutlinedButton(
                        onClick = { showImportBox = !showImportBox },
                        modifier = Modifier.weight(1f)
                    ) {
                        Text("Nhập JSON", fontSize = 12.sp)
                    }
                }

                if (showImportBox) {
                    OutlinedTextField(
                        value = importText,
                        onValueChange = { importText = it },
                        label = { Text("Dán JSON cấu hình tại đây") },
                        minLines = 3,
                        maxLines = 5,
                        modifier = Modifier.fillMaxWidth()
                    )
                    Button(
                        onClick = {
                            onImportJson(importText)
                            importText = ""
                            showImportBox = false
                        },
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text("Xác nhận nhập JSON")
                    }
                }

                HorizontalDivider(color = Color(0xFF1E293B))

                Text(
                    text = "Cấu hình riêng đã lưu (${customNodes.size})",
                    fontSize = 13.sp,
                    fontWeight = FontWeight.SemiBold,
                    color = Color(0xFFF1F5F9)
                )

                if (customNodes.isEmpty()) {
                    Text(
                        text = "Chưa có cấu hình riêng. App đang dùng nguồn Xray cộng đồng GitHub tự động cập nhật.",
                        fontSize = 12.sp,
                        color = Color(0xFF64748B)
                    )
                } else {
                    customNodes.forEach { node ->
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(10.dp))
                                .background(Color(0xFF0B1324))
                                .padding(horizontal = 10.dp, vertical = 8.dp),
                            verticalAlignment = Alignment.CenterVertically,
                            horizontalArrangement = Arrangement.SpaceBetween
                        ) {
                            Column(modifier = Modifier.weight(1f)) {
                                Text(
                                    text = "${COUNTRY_MAP[node.country]?.flag ?: ""} ${node.protocol.displayName} · ${node.host}:${node.port}",
                                    fontSize = 12.sp,
                                    fontWeight = FontWeight.Medium,
                                    color = Color(0xFFE2E8F0),
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
                                )
                            }
                            TextButton(
                                onClick = { onDelete(node.id) },
                                contentPadding = PaddingValues(horizontal = 8.dp, vertical = 2.dp)
                            ) {
                                Text("Xóa", fontSize = 11.5.sp, color = Color(0xFFFB7185))
                            }
                        }
                    }
                }
            }
        },
        confirmButton = {
            TextButton(onClick = onDismiss) { Text("Đóng") }
        }
    )
}

private fun formatDuration(sec: Long): String {
    val h = sec / 3600
    val m = (sec % 3600) / 60
    val s = sec % 60
    return if (h > 0) "%d:%02d:%02d".format(h, m, s) else "%02d:%02d".format(m, s)
}

private fun formatBytes(bytes: Long): String {
    if (bytes < 1024) return "${bytes}B"
    val kb = bytes / 1024.0
    if (kb < 1024) return "%.1fKB".format(kb)
    val mb = kb / 1024.0
    if (mb < 1024) return "%.2fMB".format(mb)
    return "%.2fGB".format(mb / 1024.0)
}
