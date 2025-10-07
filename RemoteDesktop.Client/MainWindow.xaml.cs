using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace RemoteDesktop.Client;

public partial class MainWindow : Window
{
    private HubConnection? _hub;
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void BtnConnect_Click(object sender, RoutedEventArgs e)
    {
        BtnConnect.IsEnabled = false;
        BtnDisconnect.IsEnabled = true;
        string sessionId = TxtSessionId.Text.Trim();

        _hub = new HubConnectionBuilder()
            .WithUrl("https://localhost:5001/remoteHub")
            .WithAutomaticReconnect()
            .Build();

        _hub.On<byte[]>("ReceiveFrame", (bytes) =>
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    using var ms = new MemoryStream(bytes);
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    RemoteImage.Source = bi;
                }
                catch { }
            });
        });

        await _hub.StartAsync();
        await _hub.InvokeAsync("JoinSession", sessionId);
    }

    private async void BtnDisconnect_Click(object sender, RoutedEventArgs e)
    {
        BtnDisconnect.IsEnabled = false;
        BtnConnect.IsEnabled = true;
        if (_hub != null)
        {
            await _hub.StopAsync();
            await _hub.DisposeAsync();
            _hub = null;
        }
    }

    private async void RemoteImage_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_hub == null) return;
        var p = e.GetPosition(RemoteImage);
        var dto = new InputEventDto("mousedown", (int)p.X, (int)p.Y, 0, null);
        await _hub.InvokeAsync("SendInput", TxtSessionId.Text.Trim(), dto);
    }

    public record InputEventDto(string Type, int X, int Y, int Button, string? Keys);
}
