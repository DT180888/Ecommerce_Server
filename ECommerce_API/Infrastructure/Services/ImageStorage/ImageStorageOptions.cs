using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Infrastructure.Services.ImageStorage
{
    public sealed class ImageStorageOptions
    {
        // Thu m?c g?c d? luu file (vd: "wwwroot/uploads")
        public string RootPath { get; init; } = "wwwroot/uploads";
        // Base URL public tuong ?ng (vd: "/uploads")
        public string BaseUrl { get; init; } = "/uploads";
        // Gi?i h?n kích thu?c (bytes) - ví d? 10 MB
        public long MaxFileSizeBytes { get; init; } = 10 * 1024 * 1024;
        // Cho phép nh?ng mime types nào
        public string[] AllowedMimeTypes { get; init; } =
            new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
    }
}
