param(
    [string]$HostIP = "152.42.254.211",
    [string]$Password = "ngoc2806Anh",
    [string]$LocalFile = "gateway/appsettings.json",
    [string]$RemotePath = "/root/sfms-gateway/gateway/appsettings.json"
)

$content = Get-Content $LocalFile -Raw
$encoded = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($content))

$command = "echo $encoded | base64 -d > $RemotePath"

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "ssh"
$psi.Arguments = "-o StrictHostKeyChecking=no root@$HostIP $command"
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true

$p = New-Object System.Diagnostics.Process
$p.StartInfo = $psi
$p.Start() | Out-Null

Start-Sleep -Milliseconds 500
$p.StandardInput.WriteLine($Password)
$p.StandardInput.Flush()

$stdout = $p.StandardOutput.ReadToEnd()
$stderr = $p.StandardError.ReadToEnd()
$p.WaitForExit()

Write-Output $stdout
Write-Error $stderr
exit $p.ExitCode
