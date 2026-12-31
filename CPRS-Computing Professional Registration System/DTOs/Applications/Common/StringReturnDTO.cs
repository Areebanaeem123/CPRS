namespace DTO.Primitives;

public sealed class StringReturnDTO
{
    public bool IsError { get; set; }
    public string message { get; set; } = string.Empty;
}
