namespace Silo.Application.Features;

public class UpdateStationByIdCommand : IRequest<UpdateStationByIdVm>
{
    public int? Id { get; set; }
    public string? Code { get; set; }
    public string? Name { get; set; }
    public StationTypeEnum? Type { get; set; }
    public StationStatusEnum? StationStatus { get; set; }
    public string? Readers { get; set; }
    public string? Desc { get; set; }
    public string? Settings { get; set; }
    public List<string> ChoosenFromProductTypes { get; set; } = new();
    public string? From { get; set; }
    public string? To { get; set; }
    public int? ActionType { get; set; }
    public string? MacAddress { get; set; }
}
