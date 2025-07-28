using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Runtime.Versioning;


namespace EInkDashboard.Monitoring.SpotifyDataMonitoring
{
    [SupportedOSPlatform("windows")]
    internal static class BitmapHelper
    {
        public static string ConvertBytesToBitmapBase64(byte[] imageBytes)
        {
            using var ms = new MemoryStream(imageBytes);
            using var original = new Bitmap(ms);

            // Resize to 64x64
            using var resized = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(resized))
            {
                g.Clear(Color.White);
                g.DrawImage(original, 0, 0, 64, 64);
            }

            // Convert to 1bpp (black and white)
            using var oneBpp = resized.Clone(
                new Rectangle(0, 0, 64, 64),
                PixelFormat.Format1bppIndexed
            );

            // Extract raw pixel data (strip BMP headers)
            BitmapData bmpData = oneBpp.LockBits(
                new Rectangle(0, 0, oneBpp.Width, oneBpp.Height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format1bppIndexed
            );

            int bytesPerLine = (oneBpp.Width + 7) / 8;
            int stride = bmpData.Stride;
            int totalBytes = bytesPerLine * oneBpp.Height;

            byte[] rawData = new byte[totalBytes];

            for (int y = 0; y < oneBpp.Height; y++)
            {
                nint srcPtr = bmpData.Scan0 + y * stride;
                Marshal.Copy(srcPtr, rawData, y * bytesPerLine, bytesPerLine);
            }

            oneBpp.UnlockBits(bmpData);


            // Invert bits (needed to properly display with GxEPD2)
            for (int i = 0; i < rawData.Length; i++)
            {
                rawData[i] = (byte)~rawData[i];
            }

            // Base64 encode
            return Convert.ToBase64String(rawData);
        }
    }

}
