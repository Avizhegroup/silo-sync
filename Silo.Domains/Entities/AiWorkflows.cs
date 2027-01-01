namespace Silo.Domains.Entities;

[Table("tbl_AiWorkflows")]
public class AiWorkflows
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(128)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string Name { get; set; } = string.Empty;

    public string DefinitionJson { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; }

    public DateTime LastUpdated { get; set; }

    public bool IsDeleted { get; set; }

    public ICollection<AiWorkflowRuns> Runs { get; set; } = new List<AiWorkflowRuns>();
}
