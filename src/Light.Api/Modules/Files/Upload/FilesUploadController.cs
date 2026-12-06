using Light.Application.Common;
using Light.Application.Modules.Files.Upload.Dtos;
using Light.Application.Modules.Files.Upload.Services;
using Microsoft.AspNetCore.Mvc;

namespace Light.Api.Modules.Files.Upload;

/// <summary>
/// 文件上传/下载：协议与存储驱动无关；S3 支持预签名直传。
/// </summary>
[ApiController]
[Route("api/v1/files")]
public sealed class FilesUploadController : ControllerBase
{
    private readonly FileUploadService _fileUploadService;

    public FilesUploadController(FileUploadService fileUploadService)
    {
        _fileUploadService = fileUploadService;
    }

    /// <summary>申请直传会话：S3 返回预签名 URL；local 返回同源 PUT。</summary>
    [HttpPost("prepare")]
    public async Task<ApiResponse<PrepareUploadData>> Prepare(
        [FromBody] PrepareUploadBody body,
        CancellationToken cancellationToken)
    {
        var data = await _fileUploadService.PrepareAsync(body, cancellationToken);
        return ApiResponse.Ok(data);
    }

    /// <summary>
    /// 本地直传落盘；S3 场景应 PUT 到预签名 upload_url，不要走本接口。
    /// 例外说明：直传协议在 local 驱动下需同源 PUT，故保留 PUT。
    /// </summary>
    [HttpPut("direct")]
    public async Task<ApiResponse<FileInfoData>> DirectPut(
        [FromQuery] string object_key,
        [FromHeader(Name = "X-Filename")] string? filename,
        CancellationToken cancellationToken)
    {
        // 1. 读取原始 body
        // 2. 写入 local 存储
        var info = await _fileUploadService.SaveDirectBytesAsync(
            object_key,
            filename ?? "file",
            Request.ContentType,
            Request.Body,
            cancellationToken);
        return ApiResponse.Ok(info);
    }

    [HttpPost("complete")]
    public async Task<ApiResponse<FileInfoData>> Complete(
        [FromBody] FileKeyBody body,
        CancellationToken cancellationToken)
    {
        var info = await _fileUploadService.CompleteAsync(body.ObjectKey, cancellationToken);
        return ApiResponse.Ok(info);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ApiResponse<FileInfoData>> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var info = await _fileUploadService.UploadAsync(
            file.FileName,
            file.ContentType,
            stream,
            file.Length,
            cancellationToken);
        return ApiResponse.Ok(info);
    }

    [HttpGet("meta")]
    public async Task<ApiResponse<FileInfoData>> Meta(
        [FromQuery] string object_key,
        CancellationToken cancellationToken)
    {
        var info = await _fileUploadService.GetMetaAsync(object_key, cancellationToken);
        return ApiResponse.Ok(info);
    }

    /// <summary>下载原始字节（非包络响应）。</summary>
    [HttpGet("download")]
    public async Task<IActionResult> Download(
        [FromQuery] string object_key,
        CancellationToken cancellationToken)
    {
        var (data, meta) = await _fileUploadService.DownloadAsync(object_key, cancellationToken);
        return File(data, meta.ContentType, meta.Filename);
    }

    [HttpPost("delete")]
    public async Task<ApiResponse<object?>> Delete(
        [FromBody] FileKeyBody body,
        CancellationToken cancellationToken)
    {
        await _fileUploadService.DeleteAsync(body.ObjectKey, cancellationToken);
        return ApiResponse.Ok(message: "ok");
    }
}
