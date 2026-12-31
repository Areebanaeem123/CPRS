using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class CPRS_DatabaseContext : DbContext
    {
        public CPRS_DatabaseContext()
        {
        }

        public CPRS_DatabaseContext(DbContextOptions<CPRS_DatabaseContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Address> Address { get; set; }
        public virtual DbSet<BankDetailChallan> BankDetailChallan { get; set; }
        public virtual DbSet<BankDetails> BankDetails { get; set; }
        public virtual DbSet<BankType> BankType { get; set; }
        public virtual DbSet<Board> Board { get; set; }
        public virtual DbSet<Card> Card { get; set; }
        public virtual DbSet<City> City { get; set; }
        public virtual DbSet<CompanyName> CompanyName { get; set; }
        public virtual DbSet<Country> Country { get; set; }
        public virtual DbSet<Daicharter> Daicharter { get; set; }
        public virtual DbSet<DaicharterCategory> DaicharterCategory { get; set; }
        public virtual DbSet<DegreeAwardingInstitute> DegreeAwardingInstitute { get; set; }
        public virtual DbSet<DepartmentCategory> DepartmentCategory { get; set; }
        public virtual DbSet<District> District { get; set; }
        public virtual DbSet<FeeCategory> FeeCategory { get; set; }
        public virtual DbSet<GraduateDocument> GraduateDocument { get; set; }
        public virtual DbSet<GraduateQualification> GraduateQualification { get; set; }
        public virtual DbSet<Institute> Institute { get; set; }
        public virtual DbSet<JobExperience> JobExperience { get; set; }
        public virtual DbSet<MemChangeSet> MemChangeSet { get; set; }
        public virtual DbSet<MemUnderGraduateQualification> MemUnderGraduateQualification { get; set; }
        public virtual DbSet<MemberShipDuration> MemberShipDuration { get; set; }
        public virtual DbSet<MembershipApplication> MembershipApplication { get; set; }
        public virtual DbSet<MembershipCategory> MembershipCategory { get; set; }
        public virtual DbSet<MembershipFee> MembershipFee { get; set; }
        public virtual DbSet<MembershipGraduateQualification> MembershipGraduateQualification { get; set; }
        public virtual DbSet<MembershipJobExperience> MembershipJobExperience { get; set; }
        public virtual DbSet<MembershipStatusLevel> MembershipStatusLevel { get; set; }
        public virtual DbSet<PaymentMethods> PaymentMethods { get; set; }
        public virtual DbSet<Person> Person { get; set; }
        public virtual DbSet<PersonDocument> PersonDocument { get; set; }
        public virtual DbSet<PersonPhoto> PersonPhoto { get; set; }
        public virtual DbSet<ProgramCategory> ProgramCategory { get; set; }
        public virtual DbSet<ProgramLevel> ProgramLevel { get; set; }
        public virtual DbSet<Qualification> Qualification { get; set; }
        public virtual DbSet<RegMembershipDuration> RegMembershipDuration { get; set; }
        public virtual DbSet<Region> Region { get; set; }
        public virtual DbSet<RegisterNumberCount> RegisterNumberCount { get; set; }
        public virtual DbSet<RegisteredMembership> RegisteredMembership { get; set; }
        public virtual DbSet<Renewal> Renewal { get; set; }
        public virtual DbSet<Roles> Roles { get; set; }
        public virtual DbSet<StatusLevel> StatusLevel { get; set; }
        public virtual DbSet<UndergraduateDocument> UndergraduateDocument { get; set; }
        public virtual DbSet<UndergraduateQualification> UndergraduateQualification { get; set; }
        public virtual DbSet<Users> Users { get; set; }
        public virtual DbSet<UsersClaims> UsersClaims { get; set; }
        public virtual DbSet<UsersLogins> UsersLogins { get; set; }
        public virtual DbSet<UsersRoles> UsersRoles { get; set; }

        // Unable to generate entity type for table 'dbo.SQL_CustomFK'. Please see the warning messages.
        // Unable to generate entity type for table 'dbo.SQL_FixColumn'. Please see the warning messages.
        // Unable to generate entity type for table 'dbo.SQL_FKDisplayMember'. Please see the warning messages.
        // Unable to generate entity type for table 'dbo.SQL_Sequence'. Please see the warning messages.

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            
            if (!optionsBuilder.IsConfigured)
            {

                optionsBuilder.UseSqlServer("Server=10.72.6.45;initial catalog=CPRS_Database;user id=DEV_AAS;password=Devaas@123;Trusted_Connection=False; MultipleActiveResultSets=true;TrustServerCertificate=True;");
                optionsBuilder.UseLazyLoadingProxies().UseSqlServer("Server=10.72.6.45;initial catalog=CPRS_Database;user id=DEV_AAS;password=Devaas@123;Trusted_Connection=False; MultipleActiveResultSets=true;TrustServerCertificate=True;");

                //optionsBuilder.UseSqlServer("Server=10.179.4.3;Database=CPRS_Database;User Id=NCEAC-DB;Password=Pass$Word#UAT@DB@@dmin;MultipleActiveResultSets=true;");
                //optionsBuilder.UseLazyLoadingProxies().UseSqlServer("Server=10.179.4.3;Database=CPRS_Database;User Id=NCEAC-DB;Password=Pass$Word#UAT@DB@@dmin;MultipleActiveResultSets=true;");


            }


        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "2.2.0-rtm-35687");

            modelBuilder.Entity<Address>(entity => 
            {
                entity.Property(e => e.Address1).HasColumnName("Address").IsRequired(false);

                entity.HasOne(d => d.City)
                    .WithMany(p => p.Address)
                    .HasForeignKey(d => d.CityId)
                    .HasConstraintName("FK_Address_City");

                entity.HasOne(d => d.Country)
                    .WithMany(p => p.Address)
                    .HasForeignKey(d => d.CountryId)
                    .HasConstraintName("FK_Address_Address");

                entity.HasOne(d => d.District)
                    .WithMany(p => p.Address)
                    .HasForeignKey(d => d.DistrictId)
                    .HasConstraintName("FK_Address_District");

                entity.HasOne(d => d.Region)
                    .WithMany(p => p.Address)
                    .HasForeignKey(d => d.RegionId)
                    .HasConstraintName("FK_Address_Region");
            });

            modelBuilder.Entity<BankDetailChallan>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.HasOne(d => d.BankDetail)
                    .WithMany(p => p.BankDetailChallan)
                    .HasForeignKey(d => d.BankDetailId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_BankDetailChallan_BankDetails");
            });

            modelBuilder.Entity<BankDetails>(entity =>
            {
                entity.Property(e => e.BankDetails1).HasColumnName("BankDetails");

                entity.Property(e => e.DepositDate).HasColumnType("date");

                entity.Property(e => e.DepositSlipNumber).HasMaxLength(50);

                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.HasOne(d => d.Application)
                    .WithMany(p => p.BankDetails)
                    .HasForeignKey(d => d.ApplicationId)
                    .HasConstraintName("FK_BankDetails_MembershipApplication");

                entity.HasOne(d => d.BankType)
                    .WithMany(p => p.BankDetailsBankType)
                    .HasForeignKey(d => d.BankTypeId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_BankDetails_BankType");

                entity.HasOne(d => d.PaymentType)
                    .WithMany(p => p.BankDetails)
                    .HasForeignKey(d => d.PaymentTypeId)
                    .HasConstraintName("FK_BankDetails_PaymentMethods");

                entity.HasOne(d => d.Renewal)
                    .WithMany(p => p.BankDetails)
                    .HasForeignKey(d => d.RenewalId)
                    .HasConstraintName("FK_BankDetails_Renewal");

                entity.HasOne(d => d.TransferFromNavigation)
                    .WithMany(p => p.BankDetailsTransferFromNavigation)
                    .HasForeignKey(d => d.TransferFrom)
                    .HasConstraintName("FK_BankDetails_BankType1");
            });

            modelBuilder.Entity<BankType>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<Board>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<Card>(entity =>
            {
                entity.Property(e => e.CardNumber).IsRequired();

                entity.Property(e => e.CardType).HasMaxLength(50);

                entity.Property(e => e.CardYear).HasMaxLength(50);

                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.ExpiryDate).HasColumnType("date");

                entity.Property(e => e.StartDate).HasColumnType("date");

                entity.HasOne(d => d.RegMem)
                    .WithMany(p => p.Card)
                    .HasForeignKey(d => d.RegMemId)
                    .HasConstraintName("FK_Card_RegisteredMembership");
            });

            modelBuilder.Entity<City>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);

                entity.HasOne(d => d.Country)
                    .WithMany(p => p.City)
                    .HasForeignKey(d => d.CountryId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_City_Country");

                entity.HasOne(d => d.Region)
                    .WithMany(p => p.City)
                    .HasForeignKey(d => d.RegionId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_City_Region");
            });

            modelBuilder.Entity<CompanyName>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<Country>(entity =>
            {
                entity.Property(e => e.Code)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false);

                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<Daicharter>(entity =>
            {
                entity.ToTable("DAICharter");

                entity.Property(e => e.ApprovalDate).HasColumnType("date");

                entity.HasOne(d => d.Category)
                    .WithMany(p => p.Daicharter)
                    .HasForeignKey(d => d.CategoryId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_DAICharter_DAICharterCategory");

                entity.HasOne(d => d.Region)
                    .WithMany(p => p.Daicharter)
                    .HasForeignKey(d => d.RegionId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_DAICharter_Region");
            });

            modelBuilder.Entity<DaicharterCategory>(entity =>
            {
                entity.ToTable("DAICharterCategory");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<DegreeAwardingInstitute>(entity =>
            {
                entity.Property(e => e.Id).ValueGeneratedNever();

                entity.Property(e => e.Email).HasMaxLength(50);

                entity.Property(e => e.FaxNumber).HasMaxLength(50);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);

                entity.Property(e => e.PhoneNumber).IsUnicode(false);

                entity.Property(e => e.Sector)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false);

                entity.Property(e => e.Yoe)
                    .HasColumnName("YOE")
                    .HasColumnType("date");

                entity.HasOne(d => d.Address)
                    .WithMany(p => p.DegreeAwardingInstitute)
                    .HasForeignKey(d => d.AddressId)
                    .HasConstraintName("FK_DegreeAwardingInstitute_Address");

                entity.HasOne(d => d.Charter)
                    .WithMany(p => p.DegreeAwardingInstitute)
                    .HasForeignKey(d => d.CharterId)
                    .HasConstraintName("FK_DegreeAwardingInstitute_DAICharter");
            });

            modelBuilder.Entity<DepartmentCategory>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<District>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);

                entity.HasOne(d => d.Region)
                    .WithMany(p => p.District)
                    .HasForeignKey(d => d.RegionId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_District_Region");
            });

            modelBuilder.Entity<FeeCategory>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<GraduateDocument>(entity =>
            {
                entity.Property(e => e.Degree);

                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.Transcript2);

                entity.Property(e => e.Transcript1);

                entity.HasOne(d => d.Graduate)
                    .WithMany(p => p.GraduateDocument)
                    .HasForeignKey(d => d.GraduateId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_GraduateDocument_GraduateQualification");
            });

            modelBuilder.Entity<GraduateQualification>(entity =>
            {
                entity.Property(e => e.HecticketNumber).HasColumnName("HECTicketNumber");

                entity.Property(e => e.IntakeBatchSession).HasColumnName("intakeBatchSession");

                entity.Property(e => e.ObtainedCgpa).HasColumnName("obtainedCGPA");

                entity.Property(e => e.ProgramName).IsUnicode(false);

                entity.Property(e => e.TotalCgpa).HasColumnName("TotalCGPA");

                entity.HasOne(d => d.DegreeAwarding)
                    .WithMany(p => p.GraduateQualification)
                    .HasForeignKey(d => d.DegreeAwardingId)
                    .HasConstraintName("FK_GraduateQualification_DegreeAwardingInstitute");

                entity.HasOne(d => d.Institute)
                    .WithMany(p => p.GraduateQualification)
                    .HasForeignKey(d => d.InstituteId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_GraduateQualification_GraduateQualification");

                entity.HasOne(d => d.ProgramCat)
                    .WithMany(p => p.GraduateQualification)
                    .HasForeignKey(d => d.ProgramCatId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_GraduateQualification_ProgramCategory");

                entity.HasOne(d => d.Qualification)
                    .WithMany(p => p.GraduateQualification)
                    .HasForeignKey(d => d.QualificationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_GraduateQualification_Qualification");
            });

            modelBuilder.Entity<Institute>(entity =>
            {
                entity.Property(e => e.Id).ValueGeneratedNever();

                entity.Property(e => e.Aasid).HasColumnName("AASId");

                entity.Property(e => e.Email).HasMaxLength(50);

                entity.Property(e => e.FaxNumber).HasMaxLength(50);

                entity.Property(e => e.Name).IsRequired();

                entity.Property(e => e.PhoneNumber).HasMaxLength(50);

                entity.Property(e => e.PostalCode)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(e => e.WebUrl)
                    .HasColumnName("WebURL")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.Yoe)
                    .HasColumnName("YOE")
                    .HasColumnType("date");

                entity.HasOne(d => d.Address)
                    .WithMany(p => p.Institute)
                    .HasForeignKey(d => d.AddressId)
                    .HasConstraintName("FK_Institute_Address");

                entity.HasOne(d => d.DegreeAwardingInstitute)
                    .WithMany(p => p.Institute)
                    .HasForeignKey(d => d.DegreeAwardingInstituteId)
                    .HasConstraintName("FK_Institute_DegreeAwardingInstitute");
            });

            modelBuilder.Entity<JobExperience>(entity =>
            {
                entity.Property(e => e.FYPName).IsRequired(false);
                entity.Property(e => e.CompanyId).IsRequired(false);
                entity.Property(e => e.OtherCompanyName).IsRequired(false);
                entity.Property(e => e.Designation).IsRequired(false).IsUnicode(false);
                entity.Property(e => e.ContractTypeId).IsRequired(false);
                entity.Property(e => e.ContactNo).IsRequired(false);
                entity.Property(e => e.MinSalary).IsRequired(false);
                entity.Property(e => e.MaxSalary).IsRequired(false);
                entity.Property(e => e.ExperienceInYear).IsRequired(false);
                entity.Property(e => e.StartDate).IsRequired(false).HasColumnType("date");
                entity.Property(e => e.Enddate).IsRequired(false).HasColumnType("date");
                entity.Property(e => e.Status).IsRequired(false);
                entity.Property(e => e.IsLocked).IsRequired(false);

                entity.HasOne(d => d.Company)
                    .WithMany(p => p.JobExperience)
                    .HasForeignKey(d => d.CompanyId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_JobExperience_CompanyName");

                entity.HasOne(d => d.Person)
                    .WithMany(p => p.JobExperience)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_JobExperience_Person");
            });

            modelBuilder.Entity<MemChangeSet>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.HasOne(d => d.Application)
                    .WithMany(p => p.MemChangeSet)
                    .HasForeignKey(d => d.ApplicationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MemChangeSet_MembershipApplication");

                entity.HasOne(d => d.MemStatus)
                    .WithMany(p => p.MemChangeSet)
                    .HasForeignKey(d => d.MemStatusId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MemChangeSet_MembershipStatusLevel");
            });

            modelBuilder.Entity<MemUnderGraduateQualification>(entity =>
            {
                entity.HasOne(d => d.Membership)
                    .WithMany(p => p.MemUnderGraduateQualification)
                    .HasForeignKey(d => d.MembershipId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MemUnderGraduateQualification_MembershipApplication");

                entity.HasOne(d => d.UnderGraduate)
                    .WithMany(p => p.MemUnderGraduateQualification)
                    .HasForeignKey(d => d.UnderGraduateId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MemUnderGraduateQualification_UndergraduateQualification");
            });

            modelBuilder.Entity<MemberShipDuration>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.ExpiryDate).HasColumnType("date");

                entity.Property(e => e.StartDate).HasColumnType("date");

                entity.HasOne(d => d.Application)
                    .WithMany(p => p.MemberShipDuration)
                    .HasForeignKey(d => d.ApplicationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MemberShipDuration_MembershipApplication");
            });

            modelBuilder.Entity<MembershipApplication>(entity =>
            {
                entity.Property(e => e.CreatedDate).HasColumnType("date");

                entity.HasOne(d => d.MemJobExperience)
                    .WithMany(p => p.MembershipApplication)
                    .HasForeignKey(d => d.MemJobExperienceId)
                    .HasConstraintName("FK_MembershipApplication_MembershipJobExperience");

                entity.HasOne(d => d.MembershipCat)
                    .WithMany(p => p.MembershipApplication)
                    .HasForeignKey(d => d.MembershipCatId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipApplication_MembershipCategory");

                entity.HasOne(d => d.Person)
                    .WithMany(p => p.MembershipApplication)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipApplication_Person");
            });

            modelBuilder.Entity<MembershipCategory>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<MembershipFee>(entity =>
            {
                entity.HasOne(d => d.FeeCategory)
                    .WithMany(p => p.MembershipFee)
                    .HasForeignKey(d => d.FeeCategoryId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipFee_FeeCategory");

                entity.HasOne(d => d.MembershipCat)
                    .WithMany(p => p.MembershipFee)
                    .HasForeignKey(d => d.MembershipCatId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipFee_MembershipCategory");
            });

            modelBuilder.Entity<MembershipGraduateQualification>(entity =>
            {
                entity.HasOne(d => d.GraduateQualification)
                    .WithMany(p => p.MembershipGraduateQualification)
                    .HasForeignKey(d => d.GraduateQualificationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipGraduateQualification_GraduateQualification");

                entity.HasOne(d => d.MembershipApplication)
                    .WithMany(p => p.MembershipGraduateQualification)
                    .HasForeignKey(d => d.MembershipApplicationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipGraduateQualification_MembershipApplication");
            });

            modelBuilder.Entity<MembershipStatusLevel>(entity =>
            {
                entity.HasOne(d => d.MembershipCat)
                    .WithMany(p => p.MembershipStatusLevel)
                    .HasForeignKey(d => d.MembershipCatId)
                    .HasConstraintName("FK_MembershipStatusLevel_MembershipCategory");

                entity.HasOne(d => d.StatusNavigation)
                    .WithMany(p => p.MembershipStatusLevel)
                    .HasForeignKey(d => d.StatusId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MembershipStatusLevel_StatusLevel");
            });

            modelBuilder.Entity<PaymentMethods>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<Person>(entity =>
            {
                entity.Property(e => e.Cnic).HasColumnName("CNIC");

                entity.Property(e => e.Dob)
                    .HasColumnName("DOB")
                    .HasColumnType("date");

                entity.Property(e => e.Email).IsRequired();

                entity.Property(e => e.LoginId).IsRequired(false).HasMaxLength(128);

                entity.Property(e => e.Name).IsRequired();

                entity.HasOne(d => d.DomicileDetail)
                    .WithMany(p => p.PersonDomicileDetail)
                    .HasForeignKey(d => d.DomicileDetailId)
                    .HasConstraintName("FK_Person_DomicileAddress");

                entity.HasOne(d => d.Login)
                    .WithMany(p => p.Person)
                    .HasForeignKey(d => d.LoginId)
                    .HasConstraintName("FK_Person_Users");

                entity.HasOne(d => d.MailingAddress)
                    .WithMany(p => p.PersonMailingAddress)
                    .HasForeignKey(d => d.MailingAddressId)
                    .HasConstraintName("FK_Person_MailingAddress");
            });

            modelBuilder.Entity<PersonDocument>(entity =>
            {
                entity.Property(e => e.CnicFront).IsRequired();
                entity.Property(e => e.CnicBack).IsRequired(false);

                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.HasOne(d => d.Person)
                    .WithMany(p => p.PersonDocument)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_PersonDocument_Person");
            });

            modelBuilder.Entity<PersonPhoto>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.Photo).IsRequired();

                entity.HasOne(d => d.Person)
                    .WithMany(p => p.PersonPhoto)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_PersonPhoto_Person");
            });

            modelBuilder.Entity<ProgramCategory>(entity =>
            {
                entity.Property(e => e.Id).ValueGeneratedNever();

                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);

                entity.HasOne(d => d.Dep)
                    .WithMany(p => p.ProgramCategory)
                    .HasForeignKey(d => d.DepId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_ProgramCategory_DepartmentCategory");

                entity.HasOne(d => d.ProgramLevel)
                    .WithMany(p => p.ProgramCategory)
                    .HasForeignKey(d => d.ProgramLevelId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_ProgramCategory_ProgramLevel");
            });

            modelBuilder.Entity<ProgramLevel>(entity =>
            {
                entity.Property(e => e.Id).ValueGeneratedNever();

                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<Qualification>(entity =>
            {
                entity.HasOne(d => d.Person)
                    .WithMany(p => p.Qualification)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_Qualification_Person");
            });

            modelBuilder.Entity<RegMembershipDuration>(entity =>
            {
                entity.Property(e => e.ExpiryDate).HasColumnType("date");

                entity.Property(e => e.StartDate).HasColumnType("date");

                entity.HasOne(d => d.RegMembership)
                    .WithMany(p => p.RegMembershipDuration)
                    .HasForeignKey(d => d.RegMembershipId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_RegMembershipDuration_RegisteredMembership");
            });

            modelBuilder.Entity<Region>(entity =>
            {
                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);

                entity.HasOne(d => d.Country)
                    .WithMany(p => p.Region)
                    .HasForeignKey(d => d.CountryId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_Region_Country");
            });

            modelBuilder.Entity<RegisterNumberCount>(entity =>
            {
                entity.HasOne(d => d.MembershipCat)
                    .WithMany(p => p.RegisterNumberCount)
                    .HasForeignKey(d => d.MembershipCatId)
                    .HasConstraintName("FK_RegisterNumberCount_MembershipCategory");
            });

            modelBuilder.Entity<RegisteredMembership>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.RegType)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.RegYear)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasOne(d => d.Application)
                    .WithMany(p => p.RegisteredMembership)
                    .HasForeignKey(d => d.ApplicationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_RegisteredMembership_MembershipApplication");

                entity.HasOne(d => d.Person)
                    .WithMany(p => p.RegisteredMembership)
                    .HasForeignKey(d => d.PersonId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_RegisteredMembership_Person");
            });

            modelBuilder.Entity<Renewal>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.HasOne(d => d.MemFee)
                    .WithMany(p => p.Renewal)
                    .HasForeignKey(d => d.MemFeeId)
                    .HasConstraintName("FK_Renewal_MembershipFee");

                entity.HasOne(d => d.RegMem)
                    .WithMany(p => p.Renewal)
                    .HasForeignKey(d => d.RegMemId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_Renewal_RegisteredMembership");
            });

            modelBuilder.Entity<Roles>(entity =>
            {
                entity.Property(e => e.Id)
                    .HasMaxLength(128)
                    .ValueGeneratedNever();

                entity.Property(e => e.ConcurrencyStamp).HasMaxLength(128);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(32);

                entity.Property(e => e.NormalizedName)
                    .IsRequired()
                    .HasMaxLength(32);
            });

            modelBuilder.Entity<StatusLevel>(entity =>
            {
                entity.Property(e => e.EnumId).HasColumnName("EnumID");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .IsUnicode(false);
            });

            modelBuilder.Entity<UndergraduateDocument>(entity =>
            {
                entity.Property(e => e.EntryDate).HasColumnType("date");

                entity.Property(e => e.MarkSheet).IsRequired();
                entity.Property(e => e.Certificate).IsRequired(false);

                entity.HasOne(d => d.Undergraduate)
                    .WithMany(p => p.UndergraduateDocument)
                    .HasForeignKey(d => d.UndergraduateId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_UndergraduateDocument_UndergraduateQualification");
            });

            modelBuilder.Entity<UndergraduateQualification>(entity =>
            {
                entity.HasOne(d => d.Board)
                    .WithMany(p => p.UndergraduateQualification)
                    .HasForeignKey(d => d.BoardId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_UndergraduateQualification_Board");

                entity.HasOne(d => d.ProgramCat)
                    .WithMany(p => p.UndergraduateQualification)
                    .HasForeignKey(d => d.ProgramCatId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_UndergraduateQualification_ProgramCategory");

                entity.HasOne(d => d.Qualification)
                    .WithMany(p => p.UndergraduateQualification)
                    .HasForeignKey(d => d.QualificationId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_UndergraduateQualification_Qualification");
            });

            modelBuilder.Entity<Users>(entity =>
            {
                entity.HasIndex(e => new { e.NormalizedUserName, e.NormalizedEmail })
                    .HasName("IX_Normalized_UserName_Email")
                    .IsUnique();

                entity.HasIndex(e => new { e.UserName, e.Email })
                    .HasName("IX_UserName_Email")
                    .IsUnique();

                entity.Property(e => e.Id)
                    .HasMaxLength(128)
                    .ValueGeneratedNever();

                entity.Property(e => e.Address).HasMaxLength(256);

                entity.Property(e => e.ConcurrencyStamp).HasMaxLength(128);

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(e => e.FirstName).HasMaxLength(128);

                entity.Property(e => e.LastLoginDate).HasColumnType("datetime");

                entity.Property(e => e.LastName).HasMaxLength(128);

                entity.Property(e => e.LockoutEndDateTimeUtc).HasColumnType("datetime");

                entity.Property(e => e.NormalizedEmail)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(e => e.NormalizedUserName)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(e => e.PasswordHash).HasMaxLength(128);

                entity.Property(e => e.PhoneNumber).HasMaxLength(32);

                entity.Property(e => e.PhotoUrl).HasMaxLength(128);

                entity.Property(e => e.RegistrationDate).HasColumnType("datetime");

                entity.Property(e => e.SecurityStamp).HasMaxLength(128);

                entity.Property(e => e.UserName)
                    .IsRequired()
                    .HasMaxLength(64);
            });

            modelBuilder.Entity<UsersClaims>(entity =>
            {
                entity.HasIndex(e => e.UserId)
                    .HasName("IX_UserId")
                    .IsUnique();

                entity.Property(e => e.Id)
                    .HasMaxLength(128)
                    .ValueGeneratedNever();

                entity.Property(e => e.ClaimType)
                    .IsRequired()
                    .HasMaxLength(65);

                entity.Property(e => e.ClaimValue)
                    .IsRequired()
                    .HasMaxLength(65);

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.HasOne(d => d.User)
                    .WithOne(p => p.UsersClaims)
                    .HasForeignKey<UsersClaims>(d => d.UserId)
                    .HasConstraintName("FK_UsersClaims_Users");
            });

            modelBuilder.Entity<UsersLogins>(entity =>
            {
                entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

                entity.Property(e => e.LoginProvider).HasMaxLength(32);

                entity.Property(e => e.ProviderKey).HasMaxLength(64);

                entity.Property(e => e.ProviderDisplayName)
                    .IsRequired()
                    .HasMaxLength(32);

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.HasOne(d => d.User)
                    .WithMany(p => p.UsersLogins)
                    .HasForeignKey(d => d.UserId)
                    .HasConstraintName("FK_UsersLogins_Users");
            });

            modelBuilder.Entity<UsersRoles>(entity =>
            {
                entity.HasKey(e => new { e.UserId, e.RoleId });

                entity.Property(e => e.UserId).HasMaxLength(128);

                entity.Property(e => e.RoleId).HasMaxLength(128);

                entity.HasOne(d => d.Role)
                    .WithMany(p => p.UsersRoles)
                    .HasForeignKey(d => d.RoleId)
                    .HasConstraintName("FK_UsersRoles_Roles");

                entity.HasOne(d => d.User)
                    .WithMany(p => p.UsersRoles)
                    .HasForeignKey(d => d.UserId)
                    .HasConstraintName("FK_UsersRoles_Users");
            });
        }
    }
}
