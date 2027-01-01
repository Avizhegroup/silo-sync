namespace Silo.Application.Features;

/// <summary>Collects what a run produced. The MVP graph runs one node at a time, so no locking is needed.</summary>
internal sealed class WorkflowRunTrace
{
    public List<WorkflowStepDto> Steps { get; } = new();

    public long TotalTokenCount { get; set; }

    public decimal PriceUsage { get; set; }

    public bool IsPaymentRequired { get; set; }
}
