namespace Silo.Domains.Entities;

[Table("tbl_AiWorkflowRuns")]
public class AiWorkflowRuns
{
    [Key]
    public int Id { get; set; }

    public int WorkflowId { get; set; }

    public AiWorkflows? Workflow { get; set; }

    [Required]
    [StringLength(128)]
    public string UserId { get; set; } = string.Empty;

    public string Input { get; set; } = string.Empty;

    public string? Output { get; set; }

    public string? StepsJson { get; set; }

    public bool IsSuccess { get; set; }

    public long TotalTokenCount { get; set; }

    [Column(TypeName = "decimal(18,8)")]
    public decimal PriceUsage { get; set; }

    public DateTime CreatedDate { get; set; }
}
