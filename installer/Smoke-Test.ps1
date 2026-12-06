$ErrorActionPreference='Stop'
$setup = (Resolve-Path '.\out\installer\WOL-Gateway-Setup.exe').Path
$p=Start-Process $setup -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -PassThru -Wait
if($p.ExitCode -ne 0){throw "Installer exit: $($p.ExitCode)"}
$root=Join-Path $env:ProgramFiles 'WOL Gateway'
$manage=Join-Path $root 'Manage-Service.ps1'
try {
    $s=Get-CimInstance Win32_Service -Filter "Name='WolGateway'"
    if(!$s -or $s.StartName -notmatch 'LocalService'){throw 'Service account incorrect'}
    if($s.State -ne 'Stopped'){throw 'Installer unexpectedly started service'}
    $ip=Get-NetIPAddress -AddressFamily IPv4 | Where-Object {$_.IPAddress -notmatch '^(127|169\.254)\.' -and $_.PrefixLength -ge 1 -and $_.PrefixLength -le 30} | Select-Object -First 1
    if(!$ip){throw 'No test adapter'}
    $bytes=[Net.IPAddress]::Parse($ip.IPAddress).GetAddressBytes()
    for($i=$ip.PrefixLength;$i -lt 32;$i++){ $index=[int][Math]::Floor($i/8); $bytes[$index]=$bytes[$index] -bor (1 -shl (7-($i%8))) }
    $broadcast=([Net.IPAddress]::new($bytes)).ToString()
    $config=@{AllowedSources=@('192.0.2.0/24');ListenPort=39009;Targets=@(@{Name='Synthetic test';IncomingMac='02:00:00:00:00:01';DestinationMac='02:00:00:00:00:02';LocalAddress=$ip.IPAddress;BroadcastAddress=$broadcast;Port=9})}
    $config | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $env:ProgramData 'WolGateway\config.json')
    & $manage -Action Apply
    Start-Sleep -Seconds 3
    if((Get-Service WolGateway).Status -ne 'Running'){throw 'Service not running'}
    if(!(Get-NetUDPEndpoint -LocalPort 39009 -ErrorAction SilentlyContinue)){throw 'Listener not bound'}
    if(!(Get-NetFirewallRule -Name 'WolGateway-Inbound-v1')){throw 'Missing firewall rule'}
    & $manage -Action Stop
    if((Get-Service WolGateway).Status -ne 'Stopped'){throw 'Stop failed'}
    if(Get-NetFirewallRule -Name 'WolGateway-Inbound-v1' -ErrorAction SilentlyContinue){throw 'Firewall not removed'}
} finally {
    $p=Start-Process (Join-Path $root 'unins000.exe') -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -PassThru -Wait
    if($p.ExitCode -ne 0){throw 'Uninstaller failed'}
}
if(Get-Service WolGateway -ErrorAction SilentlyContinue){throw 'Service remains installed'}
Write-Host 'Installer/service/firewall smoke test passed'
