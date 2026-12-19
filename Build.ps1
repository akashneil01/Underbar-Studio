$ErrorActionPreference="Stop"
Push-Location -LiteralPath $PSScriptRoot
try{
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /nowarn:0649 /out:IconBuild.exe IconBuild.cs Style.cs
    if($LASTEXITCODE -ne 0){throw "Icon build failed"}
    .\IconBuild.exe
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /r:System.ServiceProcess.dll /t:winexe /define:FRAME_SERVICE /nowarn:0649 /out:UnderbarFrames.exe FrameServer.cs VFrameWire.cs Frames.cs GameFrames.cs Sensors.cs
    if($LASTEXITCODE -ne 0){throw "Frame service build failed"}
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /r:System.ServiceProcess.dll /t:winexe /win32icon:Underbar.ico /nowarn:0649 /define:BOOT_ONLY /out:UnderbarClock.exe Boot.cs Edge.cs Panel.cs
    if($LASTEXITCODE -ne 0){throw "Clock build failed"}
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /r:System.ServiceProcess.dll /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Web.Extensions.dll /r:C:\Windows\System32\WinMetadata\Windows.Networking.winmd /r:C:\Windows\System32\WinMetadata\Windows.UI.winmd /r:C:\Windows\System32\WinMetadata\Windows.ApplicationModel.winmd /r:C:\Windows\System32\WinMetadata\Windows.Media.winmd /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd /r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd /r:System.Management.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:C:\Windows\System32\WinMetadata\Windows.Devices.winmd /r:C:\Windows\System32\WinMetadata\Windows.System.winmd  /t:winexe /win32icon:Underbar.ico /resource:UnderbarFrames.exe,UnderbarFrames.exe /resource:UnderbarClock.exe,UnderbarClock.exe /out:UnderbarStudio.exe Studio.cs Runtime.cs Style.cs Devices.cs DisplayTest.cs Handover.cs Panel.cs Sensors.cs Engine.cs Faces.cs Scenes.cs Media.cs GameFrames.cs Edge.cs Frames.cs Glow.cs Checks.cs V*.cs
    if ($LASTEXITCODE -ne 0){throw "Build failed"}
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /t:winexe /win32icon:Underbar.ico /resource:UnderbarStudio.exe,UnderbarStudio.exe /resource:Guide.txt,Guide.txt /resource:UnderbarRender.lua,UnderbarRender.lua /out:UnderbarSetup.exe Setup.cs
    if ($LASTEXITCODE -ne 0){throw "Setup build failed"}
    if($args -contains '-Test'){
        & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /r:System.ServiceProcess.dll /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" /r:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Web.Extensions.dll /r:C:\Windows\System32\WinMetadata\Windows.Networking.winmd /r:C:\Windows\System32\WinMetadata\Windows.UI.winmd /r:C:\Windows\System32\WinMetadata\Windows.ApplicationModel.winmd /r:C:\Windows\System32\WinMetadata\Windows.Media.winmd /r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd /r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd /r:System.Management.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:C:\Windows\System32\WinMetadata\Windows.Devices.winmd /r:C:\Windows\System32\WinMetadata\Windows.System.winmd /main:QA /out:QA.exe Studio.cs Runtime.cs Style.cs Devices.cs DisplayTest.cs Handover.cs Panel.cs Sensors.cs Engine.cs Faces.cs Scenes.cs Media.cs GameFrames.cs Edge.cs Frames.cs Glow.cs Checks.cs V*.cs QA.cs HandoverTest.cs
        if($LASTEXITCODE -ne 0){throw "QA build failed"}
        $boot=Start-Process .\UnderbarClock.exe -WindowStyle Hidden -PassThru -Wait -ArgumentList '--check'
        if($boot.ExitCode -ne 0){throw "Boot clock check failed"}
        $frame=Start-Process .\UnderbarFrames.exe -WindowStyle Hidden -PassThru -Wait -ArgumentList '--check'
        if($frame.ExitCode -ne 0){throw "Frame service channel test failed $($frame.ExitCode)"}
        Write-Host "Frame transport self-test OK"
        .\QA.exe
        if($LASTEXITCODE -ne 0){throw "QA failed"}
        $q=Start-Process .\UnderbarStudio.exe -WindowStyle Hidden -PassThru -Wait -ArgumentList '--check'
        if($q.ExitCode -ne 0){throw "UI check failed"}
        Get-Content .\Tests.txt
        $p=Start-Process .\UnderbarSetup.exe -WindowStyle Hidden -PassThru -Wait -ArgumentList '--verify'
        if($p.ExitCode -ne 0){throw "Setup check failed"}
        Write-Host "Setup payload verified."
    }
}finally{Pop-Location}
