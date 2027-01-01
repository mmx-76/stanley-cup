# Speaks the countdown with the male voice that comes with Windows, then art/announcer.py makes it deep and large. Only needed again when the words change.
param([string]$out = "$PSScriptRoot\..\build\voice")
New-Item -ItemType Directory -Force $out | Out-Null
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime]
$ask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
function Wait-For($op, $type) { $t = $ask.MakeGenericMethod($type).Invoke($null, @($op)); $t.Wait(); $t.Result }
$s = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$s.Voice = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Gender -eq 'Male' } | Select-Object -First 1
Write-Host "Voice: $($s.Voice.DisplayName)"
foreach ($w in @{ 3 = 'Three!'; 2 = 'Two!'; 1 = 'One!'; go = 'Go!' }.GetEnumerator()) {
    $x = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-GB'><prosody rate='0.78' pitch='-12%' volume='100'>$($w.Value)</prosody></speak>"
    $r = Wait-For ($s.SynthesizeSsmlToStreamAsync($x)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
    $d = New-Object Windows.Storage.Streams.DataReader($r.GetInputStreamAt(0)); $null = Wait-For ($d.LoadAsync([uint32]$r.Size)) ([uint32])
    $b = New-Object byte[] $r.Size; $d.ReadBytes($b); [IO.File]::WriteAllBytes("$out\$($w.Key).wav", $b)
}
