using System.ComponentModel.DataAnnotations;

internal sealed class HomeAssistantSettings
{
    [Required(AllowEmptyStrings = false)]
    public required string Token { get; set; }

    [Required(AllowEmptyStrings = false)]
    public required string Address { get; set; }

    [Required(AllowEmptyStrings = false)]
    public required string NetFreqEntityId { get; set; }
}
