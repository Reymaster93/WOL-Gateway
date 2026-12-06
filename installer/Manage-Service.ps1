param([Parameter(Mandatory=$true)][ValidateSet('Install','Apply','Stop','Status','Uninstall')][string]$Action)
$ErrorActionPreference = 'Stop'
$service = 'WolGateway'
$rule = 'WolGateway-Inbound-v1'
$root = Join-Path $env:ProgramData 'WolGateway'
$exe = Join-Path $PSScriptRoot 'service\WolGateway.Service.exe'
$config = Join-Path $root 'config.json'
function Invoke-ServiceControl([string[]]$Arguments) {
    & "$env:SystemRoot\System32\sc.exe" @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "sc.exe failed: $($Arguments -join ' ')" }
}
function Secure-Directory([string]$Path,[bool]$Logs) {
    if (Test-Path -LiteralPath $Path) {
        $item = Get-Item -LiteralPath $Path -Force
        if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Unsafe directory: $Path" }
    }
    $acl = New-Object System.Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true,$false)
    $inherit = [Security.AccessControl.InheritanceFlags]'ContainerInherit,ObjectInherit'
    $prop = [Security.AccessControl.PropagationFlags]::None
    foreach ($pair in @(@('S-1-5-18','FullControl'),@('S-1-5-32-544','FullControl'),@('S-1-5-19',$(if($Logs){'Modify'}else{'ReadAndExecute'})))) {
        $sid = New-Object System.Security.Principal.SecurityIdentifier($pair[0])
        $access = New-Object System.Security.AccessControl.FileSystemAccessRule($sid,$pair[1],$inherit,$prop,'Allow')
        $acl.AddAccessRule($access)
    }
    $acl.SetOwner((New-Object System.Security.Principal.SecurityIdentifier('S-1-5-32-544')))
    if (Test-Path -LiteralPath $Path) { Set-Acl -LiteralPath $Path -AclObject $acl } else { [IO.Directory]::CreateDirectory($Path,$acl) | Out-Null }
}
function Stop-OwnService {
    $s = Get-Service -Name $service -ErrorAction SilentlyContinue
    if ($s -and $s.Status -ne 'Stopped') { Stop-Service -Name $service -ErrorAction Stop; $s.WaitForStatus('Stopped',[TimeSpan]::FromSeconds(20)) }
}
function Remove-OwnRule { Get-NetFirewallRule -Name $rule -ErrorAction SilentlyContinue | Remove-NetFirewallRule }
switch ($Action) {
    'Install' {
        if (Get-Service -Name $service -ErrorAction SilentlyContinue) { throw 'Existing WolGateway service found. Uninstall the previous version before installing.' }
        if (Test-Path $root) { throw "Existing configuration directory: $root. Export or move your backup before reinstalling." }
        Secure-Directory $root $false
        Secure-Directory (Join-Path $root 'logs') $true
        New-Service -Name $service -BinaryPathName ('"' + $exe + '"') -DisplayName 'WOL Gateway' -Description 'Wake-on-LAN packet relay' -StartupType Manual | Out-Null
        Invoke-ServiceControl @('config',$service,'obj=','NT AUTHORITY\LocalService')
        Invoke-ServiceControl @('failure',$service,'reset=','86400','actions=','restart/5000/restart/15000/restart/60000')
        Invoke-ServiceControl @('failureflag',$service,'1')
    }
    'Apply' {
        if (!(Get-Service -Name $service -ErrorAction SilentlyContinue)) { throw 'Install WOL Gateway first' }
        $c = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json
        $port = [int]$c.ListenPort
        if ($port -lt 1 -or $port -gt 65535 -or @($c.AllowedSources).Count -eq 0) { throw 'Invalid configuration' }
        foreach ($n in $c.AllowedSources) {
            if ($n -notmatch '^([0-9]{1,3}\.){3}[0-9]{1,3}/([1-9]|[12][0-9]|3[012])$') { throw "Invalid source CIDR: $n" }
            $ip = [Net.IPAddress]::Parse(($n -split '/')[0])
            if ($ip.AddressFamily -ne 'InterNetwork') { throw 'IPv4 only' }
        }
        Stop-OwnService
        Set-Service -Name $service -StartupType Manual
        Remove-OwnRule
        if (Get-NetUDPEndpoint -LocalPort $port -ErrorAction SilentlyContinue) { throw "UDP $port is already in use. Stop the conflicting relay yourself or choose another port." }
        Remove-OwnRule
        try {
            New-NetFirewallRule -Name $rule -DisplayName 'WOL Gateway (managed)' -Direction Inbound -Action Allow -Protocol UDP -LocalPort $port -RemoteAddress @($c.AllowedSources) -Program $exe -Profile Any | Out-Null
            Set-Service -Name $service -StartupType Automatic
            Start-Service -Name $service
        } catch { Set-Service -Name $service -StartupType Manual; Remove-OwnRule; throw }
    }
    'Stop' { Stop-OwnService; Set-Service -Name $service -StartupType Manual; Remove-OwnRule }
    'Status' { Get-Service -Name $service | Format-List Name,Status,StartType | Out-String | Write-Output; Get-NetFirewallRule -Name $rule -ErrorAction SilentlyContinue | Format-Table DisplayName,Enabled | Out-String | Write-Output }
    'Uninstall' {
        if (Get-Service -Name $service -ErrorAction SilentlyContinue) { Stop-OwnService; Invoke-ServiceControl @('delete',$service) }
        Remove-OwnRule
        # Keep user data for export/recovery; never remove unrelated services.
    }
}
