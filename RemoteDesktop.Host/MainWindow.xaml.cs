using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace RemoteDesktop.Host;

public partial class MainWindow : Window
{
    private HubConnection? _hub;
    private CancellationTokenSource? _cts;
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void BtnStart_Click(object sender, RoutedEventArgs e)
    {
        BtnStart.IsEnabled = false;
        BtnStop.IsEnabled = true;
        string sessionId = TxtSessionId.Text.Trim();
        _hub = new HubConnectionBuilder()
            .WithUrl("https://localhost:5001/remoteHub")
            .WithAutomaticReconnect()
            .Build();

        _hub.On<string>("ControllerJoined", (id) =>
        {
            Dispatcher.Invoke(() => MessageBox.Show("Controller joined: " + id));
        });

        _hub.On<object>("ReceiveInput", (obj) =>
        {
            // Input is received as JSON object; simple approach: parse into dynamic-like structure
            try
            {
                var json = System.Text.Json.JsonSerializer.Serialize(obj);
                var dto = System.Text.Json.JsonSerializer.Deserialize<InputEventDto>(json);
                if (dto != null) HandleInput(dto);
            }
            catch { }
        });

        await _hub.StartAsync();
        await _hub.InvokeAsync("RegisterHost", sessionId);

        _cts = new CancellationTokenSource();
        _ = Task.Run(() => CaptureLoop(sessionId, _cts.Token));
    }

    private async void BtnStop_Click(object sender, RoutedEventArgs e)
    {
        BtnStop.IsEnabled = false;
        BtnStart.IsEnabled = true;
        _cts?.Cancel();
        if (_hub != null)
        {
            await _hub.StopAsync();
            await _hub.DisposeAsync();
            _hub = null;
        }
    }

    private async Task CaptureLoop(string sessionId, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                using var bmp = CapturePrimaryScreenBitmap();
                byte[] jpeg;
                using (var ms = new MemoryStream())
                {
                    var jpegEncoder = GetEncoder(ImageFormat.Jpeg);
                    var encParams = new EncoderParameters(1);
                    encParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 60L);
                    bmp.Save(ms, jpegEncoder, encParams);
                    jpeg = ms.ToArray();
                }

                Dispatcher.Invoke(() =>
                {
                    using var ms2 = new MemoryStream(jpeg);
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms2;
                    bi.EndInit();
                    PreviewImage.Source = bi;
                });

                if (_hub != null)
                {
                    try
                    {
                        await _hub.InvokeAsync("SendFrame", sessionId, jpeg);
                    }
                    catch { }
                }

                await Task.Delay(80, token); // ~12 FPS
            }
        }
        catch (OperationCanceledException) { }
    }

    private static Bitmap CapturePrimaryScreenBitmap()
    {
        var screenWidth = (int)SystemParameters.PrimaryScreenWidth;
        var screenHeight = (int)SystemParameters.PrimaryScreenHeight;
        var bmp = new Bitmap(screenWidth, screenHeight, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
        return bmp;
    }

    private static ImageCodecInfo GetEncoder(ImageFormat format)
    {
        var codecs = ImageCodecInfo.GetImageDecoders();
        foreach (var codec in codecs)
        {
            if (codec.FormatID == format.Guid) return codec;
        }
        throw new Exception("Encoder not found");
    }

    // Simple input DTO matching server
    public record InputEventDto(string Type, int X, int Y, int Button, string? Keys);

    // Inject mouse via SendInput
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public int type;
        public MOUSEKEYBDHARDWAREINPUT mkhi;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct MOUSEKEYBDHARDWAREINPUT
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    const int INPUT_MOUSE = 0;
    const uint MOUSEEVENTF_MOVE = 0x0001;
    const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
    const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    const uint MOUSEEVENTF_LEFTUP = 0x0004;

    private void HandleInput(InputEventDto dto)
    {
        if (dto.Type == "mousedown")
        {
            // move and left down/up
            var screenW = (int)SystemParameters.PrimaryScreenWidth;
            var screenH = (int)SystemParameters.PrimaryScreenHeight;
            int x = dto.X * 65535 / Math.Max(1, screenW);
            int y = dto.Y * 65535 / Math.Max(1, screenH);

            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].mkhi.mi.dx = x;
            inputs[0].mkhi.mi.dy = y;
            inputs[0].mkhi.mi.dwFlags = MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_MOVE | MOUSEEVENTF_LEFTDOWN;

            inputs[1].type = INPUT_MOUSE;
            inputs[1].mkhi.mi.dx = x;
            inputs[1].mkhi.mi.dy = y;
            inputs[1].mkhi.mi.dwFlags = MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_MOVE | MOUSEEVENTF_LEFTUP;

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
