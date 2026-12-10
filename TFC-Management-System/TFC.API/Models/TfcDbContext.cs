using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace TFC.API.Models;

public partial class TfcDbContext : DbContext
{
    public TfcDbContext()
    {
    }

    public TfcDbContext(DbContextOptions<TfcDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<City> Cities { get; set; }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<CustomersTyreFitmentCentre> CustomersTyreFitmentCentres { get; set; }

    public virtual DbSet<Itadmin> Itadmins { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Manager> Managers { get; set; }

    public virtual DbSet<Person> Persons { get; set; }

    public virtual DbSet<Service> Services { get; set; }

    public virtual DbSet<ServiceRequest> ServiceRequests { get; set; }

    public virtual DbSet<Status> Statuses { get; set; }

    public virtual DbSet<Task> Tasks { get; set; }

    public virtual DbSet<Technician> Technicians { get; set; }

    public virtual DbSet<TechniciansService> TechniciansServices { get; set; }

    public virtual DbSet<Tyre> Tyres { get; set; }

    public virtual DbSet<TyreBrand> TyreBrands { get; set; }

    public virtual DbSet<TyreFitmentCentre> TyreFitmentCentres { get; set; }

    public virtual DbSet<TyreFitmentCentresService> TyreFitmentCentresServices { get; set; }

    public virtual DbSet<TyreFitmentCentresTyre> TyreFitmentCentresTyres { get; set; }

    public virtual DbSet<TyreSize> TyreSizes { get; set; }

    public virtual DbSet<TyreType> TyreTypes { get; set; }

    public virtual DbSet<AuthUser> AuthUsers { get; set; }

    public virtual DbSet<Vehicle> Vehicles { get; set; }

    public virtual DbSet<VehicleMake> VehicleMakes { get; set; }

    public virtual DbSet<VehicleType> VehicleTypes { get; set; }

    public virtual DbSet<VehiclesTyresCompatibility> VehiclesTyresCompatibilities { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuthUser>(entity =>
        {
            entity.HasKey(e => e.PersonId);
            entity.ToTable("AuthUsers");
            entity.Property(e => e.PersonId).HasColumnName("Person_ID");
            entity.Property(e => e.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Role).HasMaxLength(30).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasOne(e => e.Person)
                .WithMany()
                .HasForeignKey(e => e.PersonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<City>(entity =>
        {
            entity.HasKey(e => e.CityId).HasName("PK__Cities__DE9DE0201AEF6377");

            entity.Property(e => e.CityId).HasColumnName("City_ID");
            entity.Property(e => e.CityName)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("City_Name");
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.CustomerId).HasName("PK__Customer__8CB286B9CC5A5458");

            entity.Property(e => e.CustomerId).HasColumnName("Customer_ID");
            entity.Property(e => e.PersonId).HasColumnName("Person_ID");

            entity.HasOne(d => d.Person).WithMany(p => p.Customers)
                .HasForeignKey(d => d.PersonId)
                .HasConstraintName("FK_Customers_Persons");
        });

        modelBuilder.Entity<CustomersTyreFitmentCentre>(entity =>
        {
            entity.HasKey(e => e.Ctid).HasName("PK__Customer__F4AA1BE05E87D544");

            entity.ToTable("Customers_TyreFitmentCentres");

            entity.Property(e => e.Ctid).HasColumnName("CTID");
            entity.Property(e => e.CustomerId).HasColumnName("Customer_ID");
            entity.Property(e => e.LoyaltyNo)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("Loyalty_No");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");

            entity.HasOne(d => d.Customer).WithMany(p => p.CustomersTyreFitmentCentres)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_CustTFC_Customers");

            entity.HasOne(d => d.Tfc).WithMany(p => p.CustomersTyreFitmentCentres)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_CustTFC_TFC");
        });

        modelBuilder.Entity<Itadmin>(entity =>
        {
            entity.HasKey(e => e.ItadminId).HasName("PK__ITAdmins__8919AC504299862A");

            entity.ToTable("ITAdmins");

            entity.Property(e => e.ItadminId).HasColumnName("ITAdmin_ID");
            entity.Property(e => e.PersonId).HasColumnName("Person_ID");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");

            entity.HasOne(d => d.Person).WithMany(p => p.Itadmins)
                .HasForeignKey(d => d.PersonId)
                .HasConstraintName("FK_ITAdmins_Persons");

            entity.HasOne(d => d.Tfc).WithMany(p => p.Itadmins)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_ITAdmins_TFC");
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.LocationId).HasName("PK__Location__D2BA00C2775E71EF");

            entity.Property(e => e.LocationId).HasColumnName("Location_ID");
            entity.Property(e => e.CityId).HasColumnName("City_ID");
            entity.Property(e => e.LocationName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Location_Name");
        });

        modelBuilder.Entity<Manager>(entity =>
        {
            entity.HasKey(e => e.ManagerId).HasName("PK__Managers__AE5FEF4DC66533A9");

            entity.Property(e => e.ManagerId).HasColumnName("Manager_ID");
            entity.Property(e => e.PersonId).HasColumnName("Person_ID");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");

            entity.HasOne(d => d.Person).WithMany(p => p.Managers)
                .HasForeignKey(d => d.PersonId)
                .HasConstraintName("FK_Managers_Persons");

            entity.HasOne(d => d.Tfc).WithMany(p => p.Managers)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_Managers_TFC");
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Persons__7EABD08B10236EEB");

            entity.Property(e => e.PersonId).HasColumnName("Person_ID");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("First_Name");
            entity.Property(e => e.IdNo)
                .HasMaxLength(13)
                .IsUnicode(false)
                .HasColumnName("ID_No");
            entity.Property(e => e.LastName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Last_Name");
            entity.Property(e => e.LocationId).HasColumnName("Location_ID");
            entity.Property(e => e.Street)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Username)
                .HasMaxLength(100)
                .IsUnicode(false);

            entity.HasOne(d => d.Location).WithMany(p => p.People)
                .HasForeignKey(d => d.LocationId)
                .HasConstraintName("FK_Persons_Locations");
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.ServiceId).HasName("PK__Services__BD1A239CF86106B8");

            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("Image_URL");
            entity.Property(e => e.ServiceDescription)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("Service_Description");
            entity.Property(e => e.ServiceName)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("Service_Name");
        });

        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId).HasName("PK__Service___E9C5B2937CD73E6B");

            entity.ToTable("Service_Requests");

            entity.Property(e => e.RequestId).HasColumnName("Request_ID");
            entity.Property(e => e.Note)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.RequestDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Request_Date");
            entity.Property(e => e.StatusId)
                .HasDefaultValue(1)
                .HasColumnName("Status_ID");
            entity.Property(e => e.TfcServiceId).HasColumnName("TFC_Service_ID");
            entity.Property(e => e.TotalPrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("Total_Price");
            entity.Property(e => e.TyreId).HasColumnName("Tyre_ID");

            entity.HasOne(d => d.Status).WithMany(p => p.ServiceRequests)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("FK_Requests_Status");

            entity.HasOne(d => d.TfcService).WithMany(p => p.ServiceRequests)
                .HasForeignKey(d => d.TfcServiceId)
                .HasConstraintName("FK_Requests_TFCS");

            entity.HasOne(d => d.Tyre).WithMany(p => p.ServiceRequests)
                .HasForeignKey(d => d.TyreId)
                .HasConstraintName("FK_Requests_Tyres");
        });

        modelBuilder.Entity<Status>(entity =>
        {
            entity.HasKey(e => e.StatusId).HasName("PK__Statuses__519009ACDBD5B973");

            entity.Property(e => e.StatusId).HasColumnName("Status_ID");
            entity.Property(e => e.StatusDescription)
                .HasMaxLength(250)
                .IsUnicode(false)
                .HasColumnName("Status_Description");
            entity.Property(e => e.StatusName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Status_Name");
        });

        modelBuilder.Entity<Task>(entity =>
        {
            entity.HasKey(e => e.TaskId).HasName("PK__Tasks__716F4ACD186D50A1");

            entity.Property(e => e.TaskId).HasColumnName("Task_ID");
            entity.Property(e => e.EndDate)
                .HasColumnType("datetime")
                .HasColumnName("End_Date");
            entity.Property(e => e.Note)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.RequestId).HasColumnName("Request_ID");
            entity.Property(e => e.StartDate)
                .HasColumnType("datetime")
                .HasColumnName("Start_Date");
            entity.Property(e => e.TechServiceId).HasColumnName("Tech_Service_ID");

            entity.HasOne(d => d.Request).WithMany(p => p.Tasks)
                .HasForeignKey(d => d.RequestId)
                .HasConstraintName("FK_Tasks_Requests");

            entity.HasOne(d => d.TechService).WithMany(p => p.Tasks)
                .HasForeignKey(d => d.TechServiceId)
                .HasConstraintName("FK_Tasks_TechServices");
        });

        modelBuilder.Entity<Technician>(entity =>
        {
            entity.HasKey(e => e.TechnicianId).HasName("PK__Technici__E7042423309B8128");

            entity.Property(e => e.TechnicianId).HasColumnName("Technician_ID");
            entity.Property(e => e.PersonId).HasColumnName("Person_ID");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");

            entity.HasOne(d => d.Person).WithMany(p => p.Technicians)
                .HasForeignKey(d => d.PersonId)
                .HasConstraintName("FK_Technicians_Persons");

            entity.HasOne(d => d.Tfc).WithMany(p => p.Technicians)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_Technicians_TFC");
        });

        modelBuilder.Entity<TechniciansService>(entity =>
        {
            entity.HasKey(e => e.Tsid).HasName("PK__Technici__82BB99BCE91805EF");

            entity.ToTable("Technicians_Services");

            entity.Property(e => e.Tsid).HasColumnName("TSID");
            entity.Property(e => e.TechnicianId).HasColumnName("Technician_ID");
            entity.Property(e => e.TfcServiceId).HasColumnName("TFC_Service_ID");

            entity.HasOne(d => d.Technician).WithMany(p => p.TechniciansServices)
                .HasForeignKey(d => d.TechnicianId)
                .HasConstraintName("FK_TechServices_Tech");

            entity.HasOne(d => d.TfcService).WithMany(p => p.TechniciansServices)
                .HasForeignKey(d => d.TfcServiceId)
                .HasConstraintName("FK_TechServices_TFCS");
        });

        modelBuilder.Entity<Tyre>(entity =>
        {
            entity.HasKey(e => e.TyreId).HasName("PK__Tyres__7C82AAA78C402523");

            entity.Property(e => e.TyreId).HasColumnName("Tyre_ID");
            entity.Property(e => e.CustomBrand)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Custom_Brand");
            entity.Property(e => e.CustomerId).HasColumnName("Customer_ID");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasDefaultValue("Currently at Home");
            entity.Property(e => e.TyreBrandId)
                .HasDefaultValue(41)
                .HasColumnName("Tyre_Brand_ID");
            entity.Property(e => e.TyreSizeId).HasColumnName("Tyre_Size_ID");
            entity.Property(e => e.TyreTypeId).HasColumnName("Tyre_Type_ID");

            entity.HasOne(d => d.Customer).WithMany(p => p.Tyres)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_Tyres_Customers");

            entity.HasOne(d => d.TyreBrand).WithMany(p => p.Tyres)
                .HasForeignKey(d => d.TyreBrandId)
                .HasConstraintName("FK_Tyres_Brands");

            entity.HasOne(d => d.TyreSize).WithMany(p => p.Tyres)
                .HasForeignKey(d => d.TyreSizeId)
                .HasConstraintName("FK_Tyres_Sizes");

            entity.HasOne(d => d.TyreType).WithMany(p => p.Tyres)
                .HasForeignKey(d => d.TyreTypeId)
                .HasConstraintName("FK_Tyres_Types");
        });

        modelBuilder.Entity<TyreBrand>(entity =>
        {
            entity.HasKey(e => e.Tbid).HasName("PK__Tyre_Bra__A0FE36761356085E");

            entity.ToTable("Tyre_Brands");

            entity.Property(e => e.Tbid).HasColumnName("TBID");
            entity.Property(e => e.TyreBrandName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Tyre_Brand_Name");
        });

        modelBuilder.Entity<TyreFitmentCentre>(entity =>
        {
            entity.HasKey(e => e.TfcId).HasName("PK__Tyre_Fit__451FE25CA624BA00");

            entity.ToTable("Tyre_Fitment_Centres");

            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.LocationId).HasColumnName("Location_ID");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Phone)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Street)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.Location).WithMany(p => p.TyreFitmentCentres)
                .HasForeignKey(d => d.LocationId)
                .HasConstraintName("FK_TFC_Locations");
        });

        modelBuilder.Entity<TyreFitmentCentresService>(entity =>
        {
            entity.HasKey(e => e.TfcsId).HasName("PK__TyreFitm__3C4BEFFAA52883C5");

            entity.ToTable("TyreFitmentCentres_Services");

            entity.Property(e => e.TfcsId).HasColumnName("TFCS_ID");
            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.ServicePrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("Service_Price");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");

            entity.HasOne(d => d.Service).WithMany(p => p.TyreFitmentCentresServices)
                .HasForeignKey(d => d.ServiceId)
                .HasConstraintName("FK_TFCServices_Services");

            entity.HasOne(d => d.Tfc).WithMany(p => p.TyreFitmentCentresServices)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_TFCServices_TFC");
        });

        modelBuilder.Entity<TyreFitmentCentresTyre>(entity =>
        {
            entity.HasKey(e => e.Ttid).HasName("PK__TyreFitm__837B9FC7CF8B7D85");

            entity.ToTable("TyreFitmentCentres_Tyres");

            entity.Property(e => e.Ttid).HasColumnName("TTID");
            entity.Property(e => e.StockQuantity).HasColumnName("Stock_Quantity");
            entity.Property(e => e.TfcId).HasColumnName("TFC_ID");
            entity.Property(e => e.TyreId).HasColumnName("Tyre_ID");
            entity.Property(e => e.TyreStatusId).HasColumnName("Tyre_Status_ID");
            entity.Property(e => e.UnitPrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("Unit_Price");

            entity.HasOne(d => d.Tfc).WithMany(p => p.TyreFitmentCentresTyres)
                .HasForeignKey(d => d.TfcId)
                .HasConstraintName("FK_TFCTyres_TFC");

            entity.HasOne(d => d.Tyre).WithMany(p => p.TyreFitmentCentresTyres)
                .HasForeignKey(d => d.TyreId)
                .HasConstraintName("FK_TFCTyres_Tyres");
        });

        modelBuilder.Entity<TyreSize>(entity =>
        {
            entity.HasKey(e => e.Tsid).HasName("PK__Tyre_Siz__82BB99BC5A9ED604");

            entity.ToTable("Tyre_Sizes");

            entity.Property(e => e.Tsid).HasColumnName("TSID");
            entity.Property(e => e.TyreSizeDesc)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Tyre_Size_Desc");
        });

        modelBuilder.Entity<TyreType>(entity =>
        {
            entity.HasKey(e => e.Ttid).HasName("PK__Tyre_Typ__837B9FC7D6BBFA37");

            entity.ToTable("Tyre_Types");

            entity.Property(e => e.Ttid).HasColumnName("TTID");
            entity.Property(e => e.TyreTypeName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Tyre_Type_Name");
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.HasKey(e => e.VehicleId).HasName("PK__Vehicles__CE6D7CB51F5E9DC3");

            entity.Property(e => e.VehicleId).HasColumnName("Vehicle_ID");
            entity.Property(e => e.CustomerId).HasColumnName("Customer_ID");
            entity.Property(e => e.RegistrationNumber)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("Registration_Number");
            entity.Property(e => e.VehicleMakeId).HasColumnName("Vehicle_Make_ID");
            entity.Property(e => e.VehicleModel)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("Vehicle_Model");
            entity.Property(e => e.VehicleTypeId).HasColumnName("Vehicle_Type_ID");
            entity.Property(e => e.Year)
                .HasMaxLength(4)
                .IsUnicode(false);

            entity.HasOne(d => d.Customer).WithMany(p => p.Vehicles)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_Vehicles_Customers");

            entity.HasOne(d => d.VehicleMake).WithMany(p => p.Vehicles)
                .HasForeignKey(d => d.VehicleMakeId)
                .HasConstraintName("FK_Vehicles_Makes");

            entity.HasOne(d => d.VehicleType).WithMany(p => p.Vehicles)
                .HasForeignKey(d => d.VehicleTypeId)
                .HasConstraintName("FK_Vehicles_Types");
        });

        modelBuilder.Entity<VehicleMake>(entity =>
        {
            entity.HasKey(e => e.Vmid).HasName("PK__Vehicle___16C5D6AB2CD72298");

            entity.ToTable("Vehicle_Makes");

            entity.Property(e => e.Vmid).HasColumnName("VMID");
            entity.Property(e => e.VehicleMakeName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Vehicle_Make_Name");
        });

        modelBuilder.Entity<VehicleType>(entity =>
        {
            entity.HasKey(e => e.Vtid).HasName("PK__Vehicle___B31EEE49854DF1E1");

            entity.ToTable("Vehicle_Types");

            entity.Property(e => e.Vtid).HasColumnName("VTID");
            entity.Property(e => e.VehicleTypeName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Vehicle_Type_Name");
        });

        modelBuilder.Entity<VehiclesTyresCompatibility>(entity =>
        {
            entity.HasKey(e => e.CompatibilityId).HasName("PK__Vehicles__CD89FF68CFFD2FAF");

            entity.ToTable("Vehicles_Tyres_Compatibilities");

            entity.Property(e => e.CompatibilityId).HasColumnName("Compatibility_ID");
            entity.Property(e => e.Note)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.TyreTypeId).HasColumnName("Tyre_Type_ID");
            entity.Property(e => e.VehicleTypeId).HasColumnName("Vehicle_Type_ID");

            entity.HasOne(d => d.TyreType).WithMany(p => p.VehiclesTyresCompatibilities)
                .HasForeignKey(d => d.TyreTypeId)
                .HasConstraintName("FK_Compat_TyreTypes");

            entity.HasOne(d => d.VehicleType).WithMany(p => p.VehiclesTyresCompatibilities)
                .HasForeignKey(d => d.VehicleTypeId)
                .HasConstraintName("FK_Compat_VehicleTypes");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
