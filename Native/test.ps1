$ErrorActionPreference="Stop"
Add-Type -AssemblyName PresentationFramework
$a=[Reflection.Assembly]::LoadFile((Resolve-Path "$PSScriptRoot\Ghost.exe").Path)
$w=[Windows.Markup.XamlReader]::Load($a.GetManifestResourceStream("ui"))
$e=$w.FindName('Editor')
$e.Document.Blocks.Clear()
$p=New-Object Windows.Documents.Paragraph
$r=New-Object Windows.Documents.Run 'Hello'
$r.FontWeight='Bold'
$p.Inlines.Add($r)
$e.Document.Blocks.Add($p)
$e.Document.Blocks.Add([Windows.Documents.Paragraph]::new([Windows.Documents.Run]::new('World')))
$t=$a.GetType('Ghost')
$g=[Activator]::CreateInstance($t,$true)
$f=[Reflection.BindingFlags]'Instance,NonPublic'
$t.GetField('editor',$f).SetValue($g,$e)
$t.GetMethod('ReadText',$f).Invoke($g,$null)
$data=$t.GetField('text',$f).GetValue($g)
if (($data.Item1 -join '') -ne "Hello`nWorld" -or $data[0].Item2 -ne 1) {throw "Text conversion failed"}
'Editor check passed'
$t.GetField('window',$f).SetValue($g,$w)
function Check-Estimate($expected) {
    $t.GetMethod('UpdateCount',$f).Invoke($g,$null)
    $actual=$w.FindName('Count').Text
    if ($actual -ne $expected) {throw "Expected $expected, got $actual"}
}
Check-Estimate '11 characters  •  Est. 4s'
$w.FindName('Speed').Text='60'
$w.FindName('Repeat').Text='2'
Check-Estimate '11 characters  •  Est. 8s'
$w.FindName('Accuracy').Text='50'
Check-Estimate '11 characters  •  Est. 10s'
$w.FindName('Loop').IsChecked=$true
Check-Estimate '11 characters  •  Continuous'
$w.FindName('Speed').Text=''
Check-Estimate '11 characters'
'Estimate checks passed'
$pasteHandler=$t.GetMethod('PasteTextOnly',$f).CreateDelegate([Windows.DataObjectPastingEventHandler],$g)
[Windows.DataObject]::AddPastingHandler($e,$pasteHandler)
$clip=[Windows.DataObject]::new()
$clip.SetData([Windows.DataFormats]::Bitmap,[byte[]](1,2),$false)
$paste=[Windows.DataObjectPastingEventArgs]::new($clip,$false,[Windows.DataFormats]::Bitmap)
$e.RaiseEvent($paste)
if(!$paste.CommandCancelled){throw 'Bitmap accepted'}
$clip.SetText('Keep text')
$paste=[Windows.DataObjectPastingEventArgs]::new($clip,$false,[Windows.DataFormats]::Bitmap)
$e.RaiseEvent($paste)
if($paste.CommandCancelled -or $paste.FormatToApply -ne [Windows.DataFormats]::UnicodeText){throw 'Text fallback failed'}
'Paste checks passed'
$w.FindName('Speed').Text='120'
$w.FindName('Loop').IsChecked=$false
$timer=$t.GetField('timer',$f).GetValue($g)
$start=$t.GetMethod('Start',$f)
$check=$t.GetMethod('CheckTarget',$f)
$locked=$t.GetField('target',$f)
$start.Invoke($g,@([IntPtr]101))
$deadline=$t.GetField('due',$f).GetValue($g)
$start.Invoke($g,@([IntPtr]102))
if(!$timer.IsEnabled -or $locked.GetValue($g) -ne [IntPtr]101 -or $deadline -ne $t.GetField('due',$f).GetValue($g)){throw 'Duplicate start changed run'}
if($check.Invoke($g,@([IntPtr]102,[IntPtr]100,$true)) -or $timer.IsEnabled){throw 'Countdown did not cancel'}
$start.Invoke($g,@([IntPtr]::Zero))
$null=$check.Invoke($g,@([IntPtr]100,[IntPtr]100,$true))
if($locked.GetValue($g) -ne [IntPtr]::Zero){throw 'Locked to AutoTyper'}
$null=$check.Invoke($g,@([IntPtr]103,[IntPtr]100,$true))
if(!$check.Invoke($g,@([IntPtr]103,[IntPtr]100,$false))){throw 'Lost valid target'}
if($check.Invoke($g,@([IntPtr]104,[IntPtr]100,$false)) -or $timer.IsEnabled){throw 'Target changed'}
$start.Invoke($g,@([IntPtr]::Zero))
if($check.Invoke($g,@([IntPtr]105,[IntPtr]100,$false))){throw 'Accepted late target'}
'Window lock and duplicate start checks passed'
$t.GetField('countingDown',$f).SetValue($g,$false)
$t.GetField('due',$f).SetValue($g,[datetime]::MinValue)
$target=[Windows.Window]::new()
$box=[Windows.Controls.TextBox]::new()
$target.Content=$box
$target.Title='Ghost local typing test'
$target.Show()
try {
    $target.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
    $null=(New-Object -ComObject WScript.Shell).AppActivate($target.Title)
    $null=$target.Activate()
    $target.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
    $null=$box.Focus()
    $handle=[Windows.Interop.WindowInteropHelper]::new($target).Handle
    $t.GetField('target',$f).SetValue($g,$handle)
    $t.GetField('speed',$f).SetValue($g,120)
    $t.GetField('accuracy',$f).SetValue($g,100)
    $data.Clear()
    $data.Add([Tuple]::Create([char]'Z',0))
    $t.GetField('repeats',$f).SetValue($g,1)
    $t.GetMethod('Tick',$f).Invoke($g,$null)
    $target.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
    if($box.Text -ne 'Z'){throw "Typing check failed: $($w.FindName('Status').Text)"}
    'Local typing check passed'
} finally {$target.Close()}






