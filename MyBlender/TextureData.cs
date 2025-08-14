using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MyBlender
{
    public class TextureData
    {
        public byte[]? arr;
        private int width;
        private int height;

        public TextureData(byte[] arr, int width, int height)
        {
            this.arr = arr;
            this.width = width;
            this.height = height;
        }

        public TextureData(string texturePath)
        {
            try
            {
                var bmp = (Bitmap)Bitmap.FromFile(texturePath);
                arr = PictureToArray(bmp);
                width = bmp.Width - 1;
                height = bmp.Height - 1;
            }
            catch (Exception)
            {
                arr = null;
            }
        }

        private byte[] PictureToArray(Image img)
        {
            var bitmap = new Bitmap(img);
            var bmpdata = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, bitmap.PixelFormat);
            int numbytes = bmpdata.Stride * bitmap.Height;
            var arr = new byte[numbytes];
            IntPtr ptr = bmpdata.Scan0;
            Marshal.Copy(ptr, arr, 0, numbytes);
            bitmap.UnlockBits(bmpdata);
            return arr;
        }

        public byte[] GetPixelValues(double x, double y)
        {
            var res = new byte[4];
            if (arr != null)
            {
                var intX = (int)Math.Ceiling((Math.Clamp(x, 0, 1)) * width);
                var intY = (int)Math.Ceiling((1 - Math.Clamp(y, 0, 1)) * height);
                var offset = intY * (width + 1) + intX;
                res[0] = arr[4 * offset + 0];
                res[1] = arr[4 * offset + 1];
                res[2] = arr[4 * offset + 2];
                res[3] = arr[4 * offset + 3];
            }
            return res;
        }
    }
}
