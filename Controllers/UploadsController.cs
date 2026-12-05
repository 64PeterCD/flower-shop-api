using FlowerShop.Api.Models;
using FlowerShop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

/// <summary>Tải ảnh hoa lên (chỉ chủ shop). Trình duyệt đã thu nhỏ ảnh trước khi gửi.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class UploadsController(ImageStore images) : ControllerBase
{
    /// <summary>POST /api/uploads/image (multipart, trường "file") — trả {"url": "/uploads/..."} để gắn vào hoa.</summary>
    [HttpPost("image")]
    [RequestSizeLimit(ImageStore.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImageStore.MaxBytes + 64 * 1024)]
    public async Task<ActionResult<object>> UploadImage(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadImage("Chưa chọn ảnh.");

        if (file.Length > ImageStore.MaxBytes)
            return BadImage("Ảnh lớn quá 5 MB.");

        await using var stream = file.OpenReadStream();
        var head = new byte[12];
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, cancellationToken);
        var extension = ImageStore.DetectExtension(head.AsSpan(0, read));
        if (extension is null)
            return BadImage("Chỉ nhận ảnh JPG, PNG hoặc WebP.");

        stream.Position = 0;
        var url = await images.SaveAsync(stream, extension, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { url });
    }

    private ActionResult BadImage(string message)
    {
        ModelState.AddModelError("file", message);
        return ValidationProblem(ModelState);
    }
}
