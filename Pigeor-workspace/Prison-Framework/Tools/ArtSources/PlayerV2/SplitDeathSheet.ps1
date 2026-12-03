$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$projectDirectory=[System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$sourceFile=Join-Path $PSScriptRoot 'DieSheet.png'
$outputDirectory=[System.IO.Path]::GetFullPath((Join-Path $projectDirectory 'Assets/Prison/Art/PlayerV2/Die'))
if(-not $outputDirectory.StartsWith($projectDirectory+[System.IO.Path]::DirectorySeparatorChar,[System.StringComparison]::OrdinalIgnoreCase)){throw 'Unexpected output directory'}
[System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
$sheet=[System.Drawing.Bitmap]::FromFile($sourceFile)
try {
    if($sheet.Width -ne 56700 -or $sheet.Height -ne 1890){throw 'Expected the V2 15-frame sheet (56700 x 1890).'}
    for($i=0;$i -lt 15;$i++){
        $frame=$sheet.Clone([System.Drawing.Rectangle]::new($i*3780,0,3780,1890),[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {$frame.Save((Join-Path $outputDirectory ('Die'+$i+'.png')),[System.Drawing.Imaging.ImageFormat]::Png)} finally {$frame.Dispose()}
    }
} finally {$sheet.Dispose()}
Write-Output 'Prepared all 15 V2 death frames. Run Prison > Player > Prepare Animator in Unity.'
