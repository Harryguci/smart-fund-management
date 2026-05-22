param(
    [string]$HostIP = "152.42.254.211",
    [string]$Password = "ngoc2806Anh",
    [string]$Command = "ls"
)

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "ssh"
$psi.Arguments = "-o StrictHostKeyChecking=no root@$HostIP $Command"
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true

$p = New-Object System.Diagnostics.Process
$p.StartInfo = $psi
$p.Start() | Out-Null

# This might not work as ssh often opens /dev/tty directly
# But let's try to write the password
Start-Sleep -Milliseconds 500
$p.StandardInput.WriteLine($Password)
$p.StandardInput.Flush()

$stdout = $p.StandardOutput.ReadToEnd()
$stderr = $p.StandardError.ReadToEnd()
$p.WaitForExit()

Write-Output $stdout
Write-Error $stderr
exit $p.ExitCode
