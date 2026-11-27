using Lab_10_PMS_API.Data;
using Lab_10_PMS_API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Lab_10_PMS_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private const long MaxImageSize = 5 * 1024 * 1024;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts()
        {
            var products = await _context.Products.AsNoTracking().ToListAsync();
            return Ok(products);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            return product == null ? NotFound("Product not found") : Ok(product);
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreateProduct(
            [FromForm] Product product, [FromForm] IFormFile? photo)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            if (photo == null || photo.Length == 0)
                return BadRequest("Product image is required");

            string? imageError = await ValidateImageAsync(photo);
            if (imageError != null)
                return BadRequest(imageError);

            string savedImage = await SaveImageAsync(photo);
            product.Image = savedImage;
            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
            }
            catch
            {
                DeleteImage(savedImage);
                throw;
            }

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateProduct(
            int id, [FromForm] Product updatedProduct, [FromForm] IFormFile? photo)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound("Product not found");
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            string? newImage = null;
            if (photo != null)
            {
                if (photo.Length == 0)
                    return BadRequest("Empty image is not allowed.");
                string? imageError = await ValidateImageAsync(photo);
                if (imageError != null)
                    return BadRequest(imageError);
                newImage = await SaveImageAsync(photo);
            }

            string oldImage = product.Image;
            product.Title = updatedProduct.Title;
            product.Description = updatedProduct.Description;
            product.Price = updatedProduct.Price;
            product.Quantity = updatedProduct.Quantity;
            product.Status = updatedProduct.Status;
            if (newImage != null)
                product.Image = newImage;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (newImage != null)
                    DeleteImage(newImage);
                throw;
            }

            if (newImage != null)
                DeleteImage(oldImage);
            return Ok(product);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound("Product not found");

            string image = product.Image;
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            DeleteImage(image);
            return Ok("Product deleted successfully");
        }

        private async Task<string?> ValidateImageAsync(IFormFile photo)
        {
            if (photo.Length == 0)
                return "Empty image is not allowed.";
            if (photo.Length > MaxImageSize)
                return "Maximum image size is 5 MB.";

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                return "Only JPG, JPEG, PNG and WEBP images are allowed.";

            byte[] header = new byte[12];
            await using var stream = photo.OpenReadStream();
            int bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));

            bool isJpeg = bytesRead >= 3 &&
                header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            bool isPng = bytesRead >= 8 &&
                header.AsSpan(0, 8).SequenceEqual(
                    new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            bool isWebp = bytesRead >= 12 &&
                header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                header.AsSpan(8, 4).SequenceEqual("WEBP"u8);

            bool matches = extension switch
            {
                ".jpg" or ".jpeg" => isJpeg,
                ".png" => isPng,
                ".webp" => isWebp,
                _ => false
            };
            return matches ? null :
                "The uploaded file content does not match a supported image format.";
        }

        private async Task<string> SaveImageAsync(IFormFile photo)
        {
            string webRoot = _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot");
            string folder = Path.Combine(webRoot, "uploads");
            Directory.CreateDirectory(folder);

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            string fileName = $"{Guid.NewGuid():N}{extension}";
            string filePath = Path.Combine(folder, fileName);

            await using (var stream = new FileStream(
                filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await photo.CopyToAsync(stream);
            }
            return "/uploads/" + fileName;
        }

        private void DeleteImage(string? image)
        {
            if (string.IsNullOrWhiteSpace(image))
                return;
            string fileName = Path.GetFileName(image);
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            string webRoot = _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot");
            string filePath = Path.Combine(webRoot, "uploads", fileName);
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }
    }
}