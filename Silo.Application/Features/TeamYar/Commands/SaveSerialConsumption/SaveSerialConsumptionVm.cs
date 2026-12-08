namespace Silo.Application.Features;
public class SaveSerialConsumptionVm
{
    public List<SaveSerialConsumptionDto> Result { get; set; }
}

public class SaveSerialConsumptionDto
{
    /// <summary>
    ///  سری ساخت
    /// </summary>
    public string ProductSerial { get; set; }

    /// <summary>
    ///  آیا مصرف سری ساخت موفق بوده است؟
    /// </summary>
    public bool ConsumptionResult { get; set; }
}
