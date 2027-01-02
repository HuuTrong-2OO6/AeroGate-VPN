using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace AeroGateDesktop
{
    public static class WindowsNetwork
    {
        private const string INET_REG = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
        private const string RUN_REG = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RUN_NAME = "AeroGateVPN";

        private static bool _systemProxyOwned = false;

        [DllImport("wininet.dll", SetLastError = true)]
        private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

        private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
        private const int INTERNET_OPTION_REFRESH = 37;

        public static bool IsValidIpv4(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return false;
            string s = ip.Trim();
            string[] parts = s.Split('.');
            if (parts.Length != 4) return false;
            for (int i = 0; i < 4; i++)
            {
                int val;
                if (!int.TryParse(parts[i], out val) || val < 0 || val > 255) return false;
            }
            return true;
        }

        public static bool IsElevated()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        // -------------------- Windows System Proxy --------------------

        public static void SetSystemProxy(bool enable, int httpPort)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(INET_REG, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                        key.SetValue("ProxyServer", "127.0.0.1:" + httpPort, RegistryValueKind.String);
                        key.SetValue("ProxyOverride", "localhost;127.*;10.*;192.168.*;*.local;<local>", RegistryValueKind.String);
                        _systemProxyOwned = true;
                    }
                    else
                    {
                        key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                        _systemProxyOwned = false;
                    }
                }
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
            }
            catch { }
        }

        public static void ClearSystemProxyIfOwned()
        {
            if (_systemProxyOwned)
            {
                SetSystemProxy(false, 0);
            }
        }

        // -------------------- Auto-Start with Windows --------------------

        public static bool GetAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RUN_REG, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RUN_NAME);
                    if (val == null) return false;
                    string s = val.ToString();
                    return s.IndexOf("AeroGateVPN-PC.exe", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static void SetAutoStartEnabled(bool enable, string exePath)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RUN_REG, true))
                {
                    if (key == null) return;
                    // Remove any legacy cmd.exe / old names so Startup Apps stays clean
                    key.DeleteValue("AeroGateVPNDesktop", false);
                    key.DeleteValue("AeroGateVPNHelper", false);
                    if (enable)
                        key.SetValue(RUN_NAME, "\"" + exePath + "\" --minimized", RegistryValueKind.String);
                    else
                        key.DeleteValue(RUN_NAME, false);
                }
            }
            catch { }
        }

        // -------------------- Active Windows Network Adapters & DNS --------------------

        public static List<AdapterDnsInfo> GetActiveAdapters()
        {
            var list = new List<AdapterDnsInfo>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    string desc = (nic.Description ?? "").ToLowerInvariant();
                    if (desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("vbox") ||
                        desc.Contains("hyper-v") || desc.Contains("tap-") || desc.Contains("wintun") ||
                        desc.Contains("bluetooth")) continue;

                    var props = nic.GetIPProperties();
                    var hasGateway = props.GatewayAddresses != null && props.GatewayAddresses.Any(g => g.Address != null && g.Address.AddressFamily == AddressFamily.InterNetwork);
                    var ipv4Dns = props.DnsAddresses
                        .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                        .Select(a => a.ToString())
                        .ToArray();

                    var info = new AdapterDnsInfo
                    {
                        Name = nic.Name,
                        Description = nic.Description,
                        InterfaceType = nic.NetworkInterfaceType.ToString(),
                        DnsServers = ipv4Dns,
                        IsDhcpDns = false
                    };
                    if (hasGateway) list.Insert(0, info);
                    else list.Add(info);
                }
            }
            catch { }

            // Fallback: include any Up non-loopback adapter if filter excluded all
            if (list.Count == 0)
            {
                try
                {
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (nic.OperationalStatus != OperationalStatus.Up) continue;
                        if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                        var props = nic.GetIPProperties();
                        var ipv4Dns = props.DnsAddresses
                            .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                            .Select(a => a.ToString())
                            .ToArray();
                        list.Add(new AdapterDnsInfo
                        {
                            Name = nic.Name,
                            Description = nic.Description,
                            InterfaceType = nic.NetworkInterfaceType.ToString(),
                            DnsServers = ipv4Dns
                        });
                    }
                }
                catch { }
            }
            return list;
        }

        public static bool ApplyAdapterDns(string adapterName, string primaryIp, string secondaryIp, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(adapterName))
            {
                error = "No active Windows network adapter selected.";
                return false;
            }
            if (!IsValidIpv4(primaryIp))
            {
                error = "Invalid primary IPv4 DNS address.";
                return false;
            }
            string safeName = adapterName.Replace("\"", "");
            var sb = new StringBuilder();
            sb.AppendFormat("netsh interface ipv4 set dnsservers name=\"{0}\" static {1} primary validate=no", safeName, primaryIp.Trim());
            if (IsValidIpv4(secondaryIp))
            {
                sb.AppendFormat(" & netsh interface ipv4 add dnsservers name=\"{0}\" {1} index=2 validate=no", safeName, secondaryIp.Trim());
            }
            sb.Append(" & ipconfig /flushdns");
            return RunCmdMaybeElevated(sb.ToString(), out error);
        }

        public static bool ResetAdapterDnsAuto(string adapterName, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(adapterName))
            {
                error = "No active Windows network adapter selected.";
                return false;
            }
            string safeName = adapterName.Replace("\"", "");
            string cmd = string.Format("netsh interface ipv4 set dnsservers name=\"{0}\" source=dhcp & ipconfig /flushdns", safeName);
            return RunCmdMaybeElevated(cmd, out error);
        }

        public static bool FlushDnsCache(out string error)
        {
            error = "";
            try
            {
                var psi = new ProcessStartInfo("ipconfig.exe", "/flushdns")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static async Task<int> MeasureDnsLatencyMsAsync(string dnsIp, int timeoutMs = 1500)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                using (var tcp = new TcpClient())
                {
                    var task = tcp.ConnectAsync(dnsIp, 53);
                    var done = await Task.WhenAny(task, Task.Delay(timeoutMs)).ConfigureAwait(false);
                    if (done == task && tcp.Connected)
                    {
                        return Math.Max(1, (int)sw.ElapsedMilliseconds);
                    }
                }
            }
            catch { }
            // Fallback: ICMP ping if TCP/53 blocked
            try
            {
                using (var ping = new Ping())
                {
                    var reply = await ping.SendPingAsync(dnsIp, timeoutMs).ConfigureAwait(false);
                    if (reply != null && reply.Status == IPStatus.Success)
                        return Math.Max(1, (int)reply.RoundtripTime);
                }
            }
            catch { }
            return -1;
        }

        private static bool RunCmdMaybeElevated(string cmdArgs, out string error)
        {
            error = "";
            try
            {
                var psi = new ProcessStartInfo("cmd.exe", "/c " + cmdArgs);
                if (IsElevated())
                {
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardError = true;
                    using (var p = Process.Start(psi))
                    {
                        string errTxt = p.StandardError.ReadToEnd();
                        p.WaitForExit(10000);
                        if (p.ExitCode != 0)
                        {
                            error = string.IsNullOrWhiteSpace(errTxt) ? ("Exit code " + p.ExitCode) : errTxt.Trim();
                            return false;
                        }
                        return true;
                    }
                }
                else
                {
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    using (var p = Process.Start(psi))
                    {
                        p.WaitForExit(15000);
                        if (p.ExitCode != 0)
                        {
                            error = "Administrator command exited with code " + p.ExitCode;
                            return false;
                        }
                        return true;
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    error = "UAC administrator permission was cancelled.";
                else
                    error = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
