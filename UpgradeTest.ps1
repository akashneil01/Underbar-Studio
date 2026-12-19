$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $root=Join-Path ([IO.Path]::GetTempPath()) ('Underbar-migration-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $root | Out-Null
    $code=Get-Content -LiteralPath Setup.cs -Raw
    $code=$code.Substring(0,$code.IndexOf('    [STAThread] static int Main'))
    $code=$code.Replace('Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)','Application.StartupPath').Replace('Environment.GetFolderPath(parent)','Path.Combine(Application.StartupPath,parent.ToString())')
    $code=$code.Replace('Registry.CurrentUser.OpenSubKey(reg,true)','new Storage()').Replace('CloseStudio(original);','').Replace('Local\UnderbarStudio6','Local\UnderbarTestMigration'+[guid]::NewGuid().ToString('N'))
    $launch=$code.IndexOf('        using(var app=Process.Start(App,"--tray"))')
    $code=$code.Substring(0,$launch)+$code.Substring($code.IndexOf('        return 0;',$launch))
    if($code.Contains('Process.Start(') -or $code.Contains('Registry.CurrentUser') -or $code.Contains('Environment.GetFolderPath')){throw 'Test harness isolation failed'}
    $code+=Get-Content -LiteralPath UpgradeFixture.txt -Raw
    Set-Content -LiteralPath (Join-Path $root 'Test.cs') -Value $code -Encoding utf8
    foreach($test in @("on","off","fail","restore")){
        $work=Join-Path $root $test
        New-Item -ItemType Directory -Path $work|Out-Null
        & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /resource:UnderbarStudio.exe,UnderbarStudio.exe /resource:Guide.txt,Guide.txt /resource:UnderbarRender.lua,UnderbarRender.lua "/out:$work\Test.exe" "$root\Test.cs"
        if($LASTEXITCODE){throw "Compile error"}
        & "$work\Test.exe" $test
        if($LASTEXITCODE){throw "Migration test $test returned $LASTEXITCODE"}
        Write-Output "PASS  Scratch shortcut migration ($test)"
    }
}finally{Pop-Location}
