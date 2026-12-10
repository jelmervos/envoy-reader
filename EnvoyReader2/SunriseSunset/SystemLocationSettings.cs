using System.ComponentModel.DataAnnotations;

internal sealed class SystemLocationSettings
{
    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }
}
