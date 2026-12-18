namespace UniFind.Services
{
    // Handles image upload safely. Registered in Program.cs and injected into controllers.
    //  - Pending report images go to PrivateUploads/ (outside wwwroot, NOT publicly reachable).
    //  - Published item images go to wwwroot/uploads/ (public).
    public class ImageService
    {
        private const long MaxBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly string _publicFolder;
        private readonly string _privateFolder;

        public ImageService(IWebHostEnvironment env)
        {
            _publicFolder = Path.Combine(env.WebRootPath, "uploads");
            _privateFolder = Path.Combine(env.ContentRootPath, "PrivateUploads");
            Directory.CreateDirectory(_publicFolder);
            Directory.CreateDirectory(_privateFolder);
        }

        // Saves to the PRIVATE folder. Returns only the file name.
        public Task<(string? FileName, string? Error)> SavePrivateAsync(IFormFile file)
            => SaveAsync(file, _privateFolder);

        // Saves to the PUBLIC folder. Returns a web path like "/uploads/abc.jpg".
        public async Task<(string? WebPath, string? Error)> SavePublicAsync(IFormFile file)
        {
            var (name, error) = await SaveAsync(file, _publicFolder);
            return (name == null ? null : "/uploads/" + name, error);
        }

        // Used on approval: copies a private image into the public folder.
        public string? CopyPrivateToPublic(string? privateFileName)
        {
            var source = GetPrivatePath(privateFileName);
            if (source == null) return null;

            var newName = Guid.NewGuid().ToString("N") + Path.GetExtension(source);
            File.Copy(source, Path.Combine(_publicFolder, newName));
            return "/uploads/" + newName;
        }

        public string? GetPrivatePath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            // GetFileName strips any folder parts, so "../../secret" cannot escape the folder.
            var path = Path.Combine(_privateFolder, Path.GetFileName(fileName));
            return File.Exists(path) ? path : null;
        }

        public void DeletePublic(string? webPath)
        {
            if (string.IsNullOrWhiteSpace(webPath)) return;
            var path = Path.Combine(_publicFolder, Path.GetFileName(webPath));
            if (File.Exists(path)) File.Delete(path);
        }

        public void DeletePrivate(string? fileName)
        {
            var path = GetPrivatePath(fileName);
            if (path != null) File.Delete(path);
        }

        public static string ContentTypeFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        // ---- internals ----
        private static async Task<(string? FileName, string? Error)> SaveAsync(IFormFile file, string folder)
        {
            var (extension, error) = await ValidateAsync(file);
            if (extension == null) return (null, error);

            // Random server-side name: the original file name is never used.
            var name = Guid.NewGuid().ToString("N") + extension;
            await using var target = File.Create(Path.Combine(folder, name));
            await file.CopyToAsync(target);
            return (name, null);
        }

        // Checks size, extension AND the real file content ("magic bytes").
        private static async Task<(string? Extension, string? Error)> ValidateAsync(IFormFile file)
        {
            if (file.Length == 0) return (null, "The selected file is empty.");
            if (file.Length > MaxBytes) return (null, "The image must be 5 MB or smaller.");

            var declared = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(declared))
                return (null, "Only JPEG, PNG or WebP images are allowed.");

            var h = new byte[12];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAtLeastAsync(h.AsMemory(), h.Length, throwOnEndOfStream: false);
            if (read < 12) return (null, "The file is not a valid image.");

            bool isJpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            bool isPng = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                         && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A;
            bool isWebp = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                          && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';

            if (isJpeg) return (".jpg", null);
            if (isPng) return (".png", null);
            if (isWebp) return (".webp", null);
            return (null, "The file content is not a valid JPEG, PNG or WebP image.");
        }
    }
}
