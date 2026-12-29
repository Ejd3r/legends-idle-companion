param([string]$OutputFile = '..\Legends Idle Companion.exe', [switch]$Checks, [switch]$Arkadas, [switch]$Deneme)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
  $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
  $refs = @('PresentationCore','PresentationFramework','WindowsBase') | ForEach-Object { "/reference:$fx\WPF\$_.dll" }
  $extra = @()
  # -Arkadas: İlk 15'i kendisi tarayan kod derlenmez, yalnız elle okutma kalır.
  if ($Arkadas) { $extra += '/define:ARKADAS' } else { $extra += 'Scan.cs' }
  # -Deneme: pencereyi odak almadan sürmek ve görüntülemek için. Gerçek oyuna bağlanamaz, yalnız sahte sayfayı okur. Yayımlanmaz.
  if ($Deneme) { $extra += '/define:DENEME','Deneme.cs' }
  if ($Checks) {
    if ($OutputFile -eq '..\Legends Idle Companion.exe') { throw 'Test icin ayri OutputFile belirtin.' }
    $extra += @('/define:CHECKS','Tests.cs','Tests17.cs','Tests18.cs','Tests19.cs','Tests20.cs')
  }
  & "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /platform:x64 /win32icon:Compass.ico /out:"$OutputFile" /resource:icons.tsv,icons.tsv Icons.cs /resource:wiki.tsv,wiki.tsv /resource:sets.tsv,sets.tsv /resource:market.tsv,market.tsv /resource:danisman.tsv,danisman.tsv /resource:dil.tsv,dil.tsv /resource:Theme.xaml,Theme.xaml /reference:System.Xaml.dll @refs App.cs Model.cs /reference:Accessibility.dll Ranking.cs Site.cs Stats.cs Market.cs Live.cs GearView.cs SetData.cs SetView.cs Guide.cs Lang.cs Advisor.cs Coach.cs Change.cs ChangeView.cs Share.cs Tree.cs Support.cs Redeem.cs /resource:agac.tsv,agac.tsv @extra
  if ($LASTEXITCODE -ne 0) { throw 'Derleme basarisiz.' }
} finally { Pop-Location }
