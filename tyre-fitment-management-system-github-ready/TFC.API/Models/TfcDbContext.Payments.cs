using Microsoft.EntityFrameworkCore;

namespace TFC.API.Models;

// Kept in its own file so the scaffolded TfcDbContext.cs does not need editing.
public partial class TfcDbContext
{
    public virtual DbSet<PaymentProof> PaymentProofs { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentProof>(entity =>
        {
            entity.ToTable("PaymentProofs");
            entity.HasKey(e => e.ProofId);
            entity.Property(e => e.ProofId).HasColumnName("Proof_ID");
            entity.Property(e => e.RequestId).HasColumnName("Request_ID");
            entity.Property(e => e.CustomerId).HasColumnName("Customer_ID");
            entity.Property(e => e.FileName).HasColumnName("File_Name").HasMaxLength(200).IsUnicode(false);
            entity.Property(e => e.ContentType).HasColumnName("Content_Type").HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.FileSize).HasColumnName("File_Size");
            entity.Property(e => e.FileData).HasColumnName("File_Data");
            entity.Property(e => e.Reference).HasColumnName("Reference").HasMaxLength(100);
            entity.Property(e => e.UploadedAt).HasColumnName("Uploaded_At").HasColumnType("datetime");
            entity.Property(e => e.ReviewStatus).HasColumnName("Review_Status").HasMaxLength(20).IsUnicode(false);
            entity.Property(e => e.ReviewedBy).HasColumnName("Reviewed_By");
            entity.Property(e => e.ReviewedAt).HasColumnName("Reviewed_At").HasColumnType("datetime");
        });
    }
}
