using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace E_Voting.Utilities
{
    public static class ImageHelper
    {
        // Saves an uploaded IFormFile as WebP to the given absolute folder path. Returns absolute saved path.
        public static async Task<string> SaveAsWebPAsync(IFormFile file, string absoluteFolderPath, string fileNameWithoutExt)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File is null or empty", nameof(file));

            Directory.CreateDirectory(absoluteFolderPath);

            using var mem = new MemoryStream();
            await file.CopyToAsync(mem);
            mem.Position = 0;

            using var image = await Image.LoadAsync(mem);

            var outFile = Path.Combine(absoluteFolderPath, fileNameWithoutExt + ".png");
            await image.SaveAsPngAsync(outFile);

            return outFile;
        }

        // Compute a simple average hash (aHash) for a stream. Returns hex string.
        public static async Task<string> ComputeAverageHashAsync(Stream imageStream)
        {
            imageStream.Position = 0;
            using var image = await Image.LoadAsync<Rgba32>(imageStream);
            // resize to 8x8 grayscale
            image.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(8, 8), Mode = ResizeMode.Stretch }).Grayscale());

            ulong bits = 0;
            double sum = 0;
            var pixels = new byte[8 * 8];
            int idx = 0;
            
            // Access pixel data from Rgba32 image using direct indexing
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    var px = image[x, y];
                    // ImageSharp returns Rgba32 pixel
                    double lum = (px.R + px.G + px.B) / 3.0;
                    pixels[idx++] = (byte)lum;
                    sum += lum;
                }
            }

            double avg = sum / 64.0;
            for (int i = 0; i < 64; i++)
            {
                if (pixels[i] >= avg)
                {
                    bits |= (1UL << i);
                }
            }

            return bits.ToString("X16");
        }

        public static int HammingDistance(string hexHash1, string hexHash2)
        {
            if (string.IsNullOrEmpty(hexHash1) || string.IsNullOrEmpty(hexHash2))
                return int.MaxValue;
            try
            {
                var v1 = Convert.ToUInt64(hexHash1, 16);
                var v2 = Convert.ToUInt64(hexHash2, 16);
                var x = v1 ^ v2;
                int setBits = 0;
                while (x != 0)
                {
                    setBits += (int)(x & 1UL);
                    x >>= 1;
                }
                return setBits;
            }
            catch
            {
                return int.MaxValue;
            }
        }
    }
}
