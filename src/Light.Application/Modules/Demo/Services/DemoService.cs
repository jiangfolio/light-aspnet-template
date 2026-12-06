using Light.Application.Modules.Demo.Dtos;
using Light.Domain.Common.Constants;
using Light.Domain.Common.Exceptions;

namespace Light.Application.Modules.Demo.Services;

/// <summary>
/// Demo 域业务逻辑（无 HTTP 依赖）。
/// </summary>
public sealed class DemoService
{
    /// <summary>
    /// 按次数重复 message，组装回声结果。
    /// </summary>
    public EchoData BuildEcho(string message, string count)
    {
        // 1. 校验消息非空
        // 2. 将数字字符串转为站内 int，并校验范围
        // 3. 生成 result 并返回（出站 count 仍为数字字符串）
        var text = (message ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(text))
        {
            throw new BizException(BizCodes.DemoEmptyMessage, "消息不能为空");
        }

        var raw = (count ?? string.Empty).Trim();
        if (raw.Length == 0 || !raw.All(char.IsDigit))
        {
            throw new BizException(BizCodes.ValidationError, "请求参数无效");
        }

        var times = int.Parse(raw);
        if (times < 1 || times > 20)
        {
            throw new BizException(BizCodes.ValidationError, "请求参数无效");
        }

        return new EchoData
        {
            Message = text,
            Count = times.ToString(),
            Result = string.Concat(Enumerable.Repeat(text, times)),
        };
    }
}
