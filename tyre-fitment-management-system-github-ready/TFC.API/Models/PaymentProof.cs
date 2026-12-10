namespace TFC.API.Models;

/// <summary>A customer's uploaded proof of payment for a service request (file is stored in the database).</summary>
public class PaymentProof
{
    public int ProofId { get; set; }
    public int RequestId { get; set; }
    public int? CustomerId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int FileSize { get; set; }
    public byte[] FileData { get; set; } = Array.Empty<byte>();
    public string? Reference { get; set; }
    public DateTime UploadedAt { get; set; }
    public string ReviewStatus { get; set; } = "Pending";
    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
