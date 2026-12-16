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
        public const string NameOfConnectionString = "SampleWebAppDb";

        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<Tag> Tags { get; set; }

        public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options) : base(options) { }

        /// <summary>
        /// All SaveChanges/SaveChangesAsync overloads come through here (or the async version below).
        /// Like EF6, added/modified entities are validated before saving and an <see cref="EntityValidationException"/> is thrown if invalid.
        /// </summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            HandleChangeTracking();
            ThrowIfValidationErrors();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            HandleChangeTracking();
            ThrowIfValidationErrors();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Saves the changes, returning validation errors in the status rather than throwing an exception
        /// </summary>
        public IStatusGeneric SaveChangesWithChecking()
        {
            try
            {
                SaveChanges();
                return new StatusGenericHandler();
            }
            catch (EntityValidationException ex)
            {
                return ex.ToStatus();
            }
        }

        public async Task<IStatusGeneric> SaveChangesWithCheckingAsync()
        {
            try
            {
                await SaveChangesAsync();
                return new StatusGenericHandler();
            }
            catch (EntityValidationException ex)
            {
                return ex.ToStatus();
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //This keeps the same database schema that EF6 created, so an existing database can still be used
            modelBuilder.Entity<Post>(entity =>
            {
                entity.Property(p => p.LastUpdated).HasColumnType("datetime");
                entity.HasOne(p => p.Blogger).WithMany(b => b.Posts).HasForeignKey(p => p.BlogId);
                entity.HasMany(p => p.Tags).WithMany(t => t.Posts)
                    .UsingEntity<Dictionary<string, object>>("TagPosts",
                        right => right.HasOne<Tag>().WithMany().HasForeignKey("Tag_TagId"),
                        left => left.HasOne<Post>().WithMany().HasForeignKey("Post_PostId"),
                        join => join.HasKey("Tag_TagId", "Post_PostId"));
            });
        }

        //--------------------------------------------------
        //private helpers

        private IEnumerable<ValidationResult> ValidateEntity(object entity)
        {
            if (entity is Tag tagToCheck)
            {
                //check for uniqueness of Tag's Slug property (note: because we may alter a Tag we need to exclude check against itself)
                if (Tags.Any(x => x.TagId != tagToCheck.TagId && x.Slug == tagToCheck.Slug))
                    return new[]
                    {
                        new ValidationResult(
                            string.Format("The Slug on tag '{0}' must be unique and is already being used.", tagToCheck.Name),
                            new[] { "Slug" })
                    };
            }

            var results = new List<ValidationResult>();
            Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true);
            return results;
        }

        private void ThrowIfValidationErrors()
        {
            var errors = ChangedEntities()
                .Where(x => x is not Dictionary<string, object>)     //the many-to-many TagPosts join rows have nothing to validate
                .SelectMany(ValidateEntity)
                .ToList();
            if (errors.Any())
                throw new EntityValidationException(errors);
        }

        private void HandleChangeTracking()
        {
            foreach (var trackUpdateClass in ChangedEntities().OfType<TrackUpdate>())
                trackUpdateClass.UpdateTrackingInfo();
        }

        private List<object> ChangedEntities()
        {
            return ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                .Select(e => e.Entity)
                .ToList();
        }
    }
}
