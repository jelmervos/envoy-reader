using System.ComponentModel.DataAnnotations;

internal sealed class PvOutputSettings
{
    [Required(AllowEmptyStrings = false)]
    public required string ApiKey { get; set; }

    [Range(1, int.MaxValue)]
    public int SystemId { get; set; }
}
