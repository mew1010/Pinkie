using System;
using System.Threading;
using Windows.Media;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.Streams;

// Müzik widget'ı için sahte oynatıcı: Windows'un medya denetimine parça bildirir, düğmelere yanıt verir. Ses çalmaz.
class Calar
{
    [MTAThread]
    static void Main(string[] a)
    {
        var k = new MediaPlayer();
        k.CommandManager.IsEnabled = false;
        var d = k.SystemMediaTransportControls;
        d.IsEnabled = d.IsPlayEnabled = d.IsPauseEnabled = d.IsNextEnabled = true;
        d.IsPreviousEnabled = false;
        var dosya = StorageFile.GetFileFromPathAsync(a[0]);
        while (dosya.Status == Windows.Foundation.AsyncStatus.Started) Thread.Sleep(10);
        var kapak = RandomAccessStreamReference.CreateFromFile(dosya.GetResults());
        int no = 1;
        Action yaz = () =>
        {
            var g = d.DisplayUpdater;
            g.Type = MediaPlaybackType.Music;
            g.MusicProperties.Title = "Deneme parçası " + no;
            g.MusicProperties.Artist = "Örnek Sanatçı";
            g.Thumbnail = kapak;
            g.Update();
        };
        d.ButtonPressed += (s, e) =>
        {
            if (e.Button == SystemMediaTransportControlsButton.Next) { no++; yaz(); }
            if (e.Button == SystemMediaTransportControlsButton.Pause) d.PlaybackStatus = MediaPlaybackStatus.Paused;
            if (e.Button == SystemMediaTransportControlsButton.Play) d.PlaybackStatus = MediaPlaybackStatus.Playing;
        };
        d.ShuffleEnabled = false;
        d.AutoRepeatMode = MediaPlaybackAutoRepeatMode.None;
        d.ShuffleEnabledChangeRequested += (s, e) => d.ShuffleEnabled = e.RequestedShuffleEnabled;
        d.AutoRepeatModeChangeRequested += (s, e) => d.AutoRepeatMode = e.RequestedAutoRepeatMode;
        Action<TimeSpan> sure = yer => d.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties { StartTime = TimeSpan.Zero, MinSeekTime = TimeSpan.Zero, EndTime = TimeSpan.FromSeconds(200), MaxSeekTime = TimeSpan.FromSeconds(200), Position = yer });
        d.PlaybackPositionChangeRequested += (s, e) => sure(e.RequestedPlaybackPosition);
        d.PlaybackStatus = MediaPlaybackStatus.Playing;
        sure(TimeSpan.FromSeconds(30));
        yaz();
        Thread.Sleep(-1);
        GC.KeepAlive(k);
    }
}
