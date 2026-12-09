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
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DataLayer.DataClasses.Concrete;
using DataLayer.DataClasses.Concrete.Helpers;
using Microsoft.EntityFrameworkCore;
using StatusGeneric;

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
            modelBuilder.Entity<Tag>().HasIndex(x => x.Slug).IsUnique();

            modelBuilder.Entity<Post>()
                .HasOne(x => x.Blogger)
                .WithMany(x => x.Posts)
                .HasForeignKey(x => x.BlogId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Post>()
                .HasMany(x => x.Tags)
                .WithMany(x => x.Posts);
        }

        /// <summary>
        /// This has been overridden to handle the updating of modified items (see p194 in DbContext book)
        /// </summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            HandleChangeTracking();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            HandleChangeTracking();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// This validates all the added/modified entities (DataAnnotations, IValidatableObject and Tag slug uniqueness)
        /// and only calls SaveChanges if there are no errors
        /// </summary>
        public IStatusGeneric SaveChangesWithChecking()
        {
            var status = ValidateChangedEntities();
            if (status.IsValid)
                SaveChanges();
            return status;
        }

        public async Task<IStatusGeneric> SaveChangesWithCheckingAsync()
        {
            var status = ValidateChangedEntities();
            if (status.IsValid)
                await SaveChangesAsync();
            return status;
        }

        //--------------------------------------------------
        //private helpers

        private StatusGenericHandler ValidateChangedEntities()
        {
            var status = new StatusGenericHandler();
            foreach (var entry in ChangeTracker.Entries()
                         .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified).ToList())
            {
                var results = new List<ValidationResult>();
                if (!Validator.TryValidateObject(entry.Entity, new ValidationContext(entry.Entity), results, true))
                    status.AddValidationResults(results);

                if (entry.Entity is Tag tagToCheck && tagToCheck.Slug != null
                    && Tags.Any(x => x.TagId != tagToCheck.TagId && x.Slug == tagToCheck.Slug))
                    status.AddError(
                        $"The Slug on tag '{tagToCheck.Name}' must be unique and is already being used.", nameof(Tag.Slug));
            }
            return status;
        }

        /// <summary>
        /// This handles going through all the entities that have changed and seeing if they need any special handling.
        /// </summary>
        private void HandleChangeTracking()
        {
            foreach (var entity in ChangeTracker.Entries()
                         .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified))
            {
                if (entity.Entity is not TrackUpdate trackUpdateClass) continue;
                trackUpdateClass.UpdateTrackingInfo();
            }
        }
    }
}
