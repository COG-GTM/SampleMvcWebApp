#region licence
// The MIT License (MIT)
// 
// Filename: SampleWebAppDb.cs
// Date Created: 2014/05/20
// 
// Copyright (c) 2014 Jon Smith (www.selectiveanalytics.com & www.thereformedprogrammer.net)
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
#endregion
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using DataLayer.DataClasses.Concrete;
using DataLayer.DataClasses.Concrete.Helpers;
using Microsoft.EntityFrameworkCore;
using StatusGeneric;

[assembly: InternalsVisibleTo("Tests")]

namespace DataLayer.DataClasses
{

    public class SampleWebAppDb : DbContext
    {
        public const string ConnectionStringName = "SampleWebAppDb";

        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<Tag> Tags { get; set; }

        public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Post>()
                .HasOne(p => p.Blogger)
                .WithMany(b => b.Posts)
                .HasForeignKey(p => p.BlogId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Post>()
                .HasMany(p => p.Tags)
                .WithMany(t => t.Posts);

            modelBuilder.Entity<Tag>()
                .HasIndex(t => t.Slug)
                .IsUnique();
        }

        /// <summary>
        /// This has been overridden to handle:
        /// a) Updating of modified items (see p194 in DbContext book)
        /// </summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            HandleChangeTracking();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        /// <summary>
        /// Same for async
        /// </summary>
        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            HandleChangeTracking();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// This validates all added/modified entities (DataAnnotations, IValidatableObject and Tag Slug uniqueness)
        /// and only saves if there are no errors
        /// </summary>
        public IStatusGeneric SaveChangesWithChecking()
        {
            var status = ValidateTrackedEntities();
            if (status.IsValid)
                SaveChanges();
            return status;
        }

        public async Task<IStatusGeneric> SaveChangesWithCheckingAsync()
        {
            var status = ValidateTrackedEntities();
            if (status.IsValid)
                await SaveChangesAsync();
            return status;
        }

        //--------------------------------------------------
        //private helpers

        private StatusGenericHandler ValidateTrackedEntities()
        {
            var status = new StatusGenericHandler();
            ChangeTracker.DetectChanges();
            var serviceProvider = new DbContextServiceProvider(this);
            foreach (var entry in ChangeTracker.Entries()
                         .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                         .ToList())
            {
                var results = new List<ValidationResult>();
                Validator.TryValidateObject(entry.Entity, new ValidationContext(entry.Entity, serviceProvider, null), results, true);
                status.AddValidationResults(results);
            }
            return status;
        }

        /// <summary>
        /// This handles going through all the entities that have changed and seeing if they need any special handling.
        /// </summary>
        private void HandleChangeTracking()
        {
            foreach (var entity in ChangeTracker.Entries()
                                                .Where(
                                                    e =>
                                                    e.State == EntityState.Added || e.State == EntityState.Modified))
            {
                (entity.Entity as TrackUpdate)?.UpdateTrackingInfo();
            }
        }

        private class DbContextServiceProvider : IServiceProvider
        {
            private readonly DbContext _context;

            public DbContextServiceProvider(DbContext context)
            {
                _context = context;
            }

            public object GetService(Type serviceType)
            {
                return serviceType == typeof(DbContext) ? _context : null;
            }
        }
    }
}
