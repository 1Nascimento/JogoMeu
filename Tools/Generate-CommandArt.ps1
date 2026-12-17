$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$artRoot=Join-Path (Split-Path $PSScriptRoot -Parent) 'Assets/_MeltAntarctica/Resources/CommandArt'
New-Item -ItemType Directory -Force $artRoot | Out-Null
function Save-Surface($name,$kind) {
 $b=[System.Drawing.Bitmap]::new(256,256);$n=[System.Drawing.Bitmap]::new(256,256);$m=[System.Drawing.Bitmap]::new(256,256)
 for($y=0;$y -lt 256;$y++){for($x=0;$x -lt 256;$x++){
  $h=0.0;$v=242;$metal=20;$smooth=70
  if($kind -eq 'steel'){$h=[Math]::Sin($y*1.7)*.045;$v=232+[int](5*[Math]::Sin($y*1.7));$metal=220;$smooth=125}
  if($kind -eq 'rubber'){$h=if(($y%32) -lt 5){-.25}else{0};$v=if(($y%32) -lt 5){190}else{238};$metal=0;$smooth=28}
  if($kind -eq 'floor'){$sx=$x%64;$sy=$y%64;$h=if($sx -lt 2 -or $sy -lt 2){-.3}elseif((($x+$y)%32) -lt 3 -and $sx -gt 8 -and $sy -gt 8){.2}else{0};$v=if($h -lt 0){110}elseif($h -gt 0){235}else{200};$metal=150;$smooth=62}
  if($kind -eq 'facade'){$h=.12*[Math]::Sin($y*[Math]::PI/16);$v=230+[int](10*[Math]::Sin($y*[Math]::PI/16));if($x -lt 3 -or $x -gt 252){$v=110};$metal=95;$smooth=95}
  if($kind -eq 'coat'){$h=.008*[Math]::Sin($x*.8)*[Math]::Sin($y*.8);$v=245+[int](2*[Math]::Sin($x*.07)*[Math]::Sin($y*.06));$metal=25;$smooth=82}
  $b.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($v,$v,$v));$n.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(128,[int](128+$h*110),255));$m.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($smooth,$metal,0,0))
 }}
 $b.Save((Join-Path $artRoot "$name-base.png"));$n.Save((Join-Path $artRoot "$name-normal.png"));$m.Save((Join-Path $artRoot "$name-mask.png"));$b.Dispose();$n.Dispose();$m.Dispose()
}
Save-Surface 'Facade' 'facade';Save-Surface 'Coating' 'coat';Save-Surface 'Steel' 'steel';Save-Surface 'Grip' 'rubber';Save-Surface 'Deck' 'floor'
$img=[System.Drawing.Bitmap]::new(1024,512);$g=[System.Drawing.Graphics]::FromImage($img);$g.SmoothingMode='AntiAlias';$g.TextRenderingHint='AntiAliasGridFit'
$bg=[System.Drawing.ColorTranslator]::FromHtml('#101d27');$g.Clear($bg)
$white=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#c2d3d7'));$cyan=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#61aaa9'));$amber=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#c49b61'));$muted=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#546d7a'));$line=[System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#395361'),2)
$f=[System.Drawing.Font]::new('Consolas',18);$small=[System.Drawing.Font]::new('Consolas',13);$title=[System.Drawing.Font]::new('Segoe UI',23,[System.Drawing.FontStyle]::Bold)
$g.FillRectangle($muted,22,20,8,40);$g.DrawString('OPERAÇÃO DEGELO  /  CENTRAL',$title,$white,44,18);$g.DrawString('ESQUEMA AMBIENTAL  •  SEM TELEMETRIA DA PARTIDA',$small,$amber,44,62)
$g.DrawLine($line,24,96,1000,96);$g.DrawString('MÓDULOS DA ESTAÇÃO',$f,$white,32,116)
$g.DrawRectangle($line,32,156,590,254);$g.DrawRectangle($line,662,156,330,254)
$g.DrawString('ÁREAS DE TRABALHO',$small,$cyan,680,171)
$labels=@('01  EQUIPAMENTOS','02  OFICINA','03  RECUPERAÇÃO','04  RELATÓRIOS','05  ARQUIVO','06  PROGRESSO','07  ENERGIA')
for($i=0;$i -lt 7;$i++){$g.DrawString($labels[$i],$small,$white,680,(205+$i*26))}
for($i=0;$i -lt 3;$i++){$g.DrawRectangle($line,68,(186+$i*63),112,43);$g.DrawRectangle($line,470,(186+$i*63),112,43);$g.DrawLine($line,180,(208+$i*63),272,(208+$i*63));$g.DrawLine($line,380,(208+$i*63),470,(208+$i*63));$g.DrawString(('0'+($i+1)),$f,$cyan,100,(190+$i*63));$g.DrawString(('0'+($i+5)),$f,$cyan,500,(190+$i*63))}
$g.DrawRectangle($line,272,185,108,180);$g.DrawString('04',$title,$amber,300,240);$g.DrawString('ACESSO',$small,$cyan,286,339)
$g.DrawString('REFERÊNCIA DE INSTALAÇÃO',$small,$muted,34,431);$g.DrawString('Use o terminal [E] para consultar dados e ações reais.',$f,$white,32,462)
$img.Save((Join-Path $artRoot 'StationScreen.png'));$g.Dispose();$img.Dispose()
