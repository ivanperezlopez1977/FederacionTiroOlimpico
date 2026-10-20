using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoEntity
{
    public class FederacionTiroOlimpicoContexto : DbContext
    {
        private readonly string _connectionString = string.Empty;
        public FederacionTiroOlimpicoContexto() { }

        public FederacionTiroOlimpicoContexto(DbContextOptions<FederacionTiroOlimpicoContexto> options)
            : base(options)
        {
            _connectionString = options?.FindExtension<Pomelo.EntityFrameworkCore.MySql.Infrastructure.Internal.MySqlOptionsExtension>()?.ConnectionString ?? string.Empty;
        }

        /*
         * add-migration CreateFederacionDB
         * To undo this action, use Remove-Migration.
         * update-database –verbose
         */

        public virtual DbSet<Deportista> DeportistaDB { get; set; }
        public virtual DbSet<Arbitro> ArbitroDB { get; set; }
        public virtual DbSet<Tirada> TiradaDB { get; set; }
        public virtual DbSet<Competicion> CompeticionDB { get; set; }
        public virtual DbSet<Modalidad> ModalidadDB { get; set; }
        public virtual DbSet<Integrante> IntegranteDB { get; set; }

        //protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        //{
        //    if (!optionsBuilder.IsConfigured)
        //    {
        //        optionsBuilder.UseMySql(_connectionString, ServerVersion.AutoDetect(_connectionString));
        //    }
        //}

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. See http://go.microsoft.com/fwlink/?LinkId=723263 for guidance on storing connection strings.
                //string connectionString = @"Server=127.0.0.1;Port=3306;Database=FederacionTiroOlimpicoDB;User=root;Password=1234;";

                optionsBuilder.UseMySql(_connectionString, ServerVersion.AutoDetect(_connectionString));
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            #region Integrante
            modelBuilder.Entity<Integrante>(x =>
            {
                x.ToTable("Integrantes");
                x.HasKey(y => y.Id);
                x.Property(t => t.Id).ValueGeneratedNever();
                x.HasOne<Deportista>(y => y.Deportista).WithOne(y => y.Integrante).HasForeignKey<Deportista>(y => y.IntegranteId).IsRequired(false);
                x.HasOne<Arbitro>(y => y.Arbitro).WithOne(y => y.Integrante).HasForeignKey<Arbitro>(y => y.IntegranteId).IsRequired(false);
                x.Property(y => y.Nombre).IsRequired(true).HasMaxLength(50).IsUnicode(false);
                x.Property(y => y.Apellidos).IsRequired(true).HasMaxLength(120).IsUnicode(false);
                x.Property(y => y.Email).IsRequired(false).HasMaxLength(200).IsUnicode(false);
                x.Property(y => y.FechaAlta).IsRequired(true);
                x.Property(y => y.Usuario).IsRequired(true).HasMaxLength(100).IsUnicode(false);
                x.Property(y => y.Password).IsRequired(true).HasMaxLength(120).IsUnicode(false);
            });
            #endregion

            #region Deportista
            modelBuilder.Entity<Deportista>(x =>
            {
                x.ToTable("Deportistas");
                x.HasKey(y => y.Id);
                x.HasMany(y => y.Tiradas);
                x.Property(t => t.Id).ValueGeneratedNever();
            });
            #endregion

            #region Árbitro
            modelBuilder.Entity<Arbitro>(x =>
            {
                x.ToTable("Arbitros");
                x.HasKey(y => y.Id);
                x.Property(t => t.Id).ValueGeneratedNever();
            });
            #endregion

            #region Tirada
            modelBuilder.Entity<Tirada>(x =>
            {
                x.ToTable("Tiradas");
                x.HasKey(y => y.Id);
                x.Property(t => t.Id).ValueGeneratedNever();
                x.HasOne(y => y.Deportista).WithMany(y => y.Tiradas).HasForeignKey(y => y.DeportistaId);
                x.HasOne(y => y.Competicion).WithMany(y => y.Tiradas).HasForeignKey(y => y.CompeticionId);
            });
            #endregion

            #region Competición
            modelBuilder.Entity<Competicion>(x =>
            {
                x.ToTable("Competiciones");
                x.HasKey(y => y.Id);
                x.Property(t => t.Id).ValueGeneratedNever();
                x.Property(y => y.Observaciones).IsRequired(false).HasMaxLength(1000).IsUnicode(false);
            });
            #endregion

            #region Modalidad
            modelBuilder.Entity<Modalidad>(x =>
            {
                x.ToTable("Modalidades");
                x.HasKey(y => y.Id);
                x.Property(t => t.Id).ValueGeneratedNever();
                x.Property(y => y.Nombre).IsRequired(true).HasMaxLength(120).IsUnicode(false);
                x.Property(y => y.Observaciones).IsRequired(false).HasMaxLength(1000).IsUnicode(false);
            });
            #endregion
        }
    }
}