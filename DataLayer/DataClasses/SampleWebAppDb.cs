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
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.DataClasses
{

    public class SampleWebAppDb : DbContext
    {
        internal const string NameOfConnectionString = "SampleWebAppDb";

        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<Tag> Tags { get; set; }

        public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Post>()
                .HasOne(p => p.Blogger)
                .WithMany(b => b.Posts)
                .HasForeignKey(p => p.BlogId);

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
        /// b) Checking that a Tag's Slug is unique (throws a ValidationException on member Slug if not)
        /// </summary>
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            HandleChangeTracking();
            CheckTagSlugsAreUnique();
            try
            {
                return base.SaveChanges(acceptAllChangesOnSuccess);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } && ex.Entries.Any(e => e.Entity is Tag))
            {
                throw DuplicateSlugException(ex.Entries.Select(e => e.Entity).OfType<Tag>().First());
            }
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            HandleChangeTracking();
            await CheckTagSlugsAreUniqueAsync(cancellationToken);
            try
            {
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } && ex.Entries.Any(e => e.Entity is Tag))
            {
                throw DuplicateSlugException(ex.Entries.Select(e => e.Entity).OfType<Tag>().First());
            }
        }

        //--------------------------------------------------
        //private helpers

        /// <summary>
        /// This handles going through all the entities that have changed and seeing if they need any special handling.
        /// </summary>
        private void HandleChangeTracking()
        {
            foreach (var trackUpdateClass in AddedOrModifiedEntities<TrackUpdate>())
                trackUpdateClass.UpdateTrackingInfo();
            ChangeTracker.DetectChanges();
        }

        private void CheckTagSlugsAreUnique()
        {
            foreach (var tagToCheck in AddedOrModifiedEntities<Tag>())
            {
                //because we may alter a Tag we need to exclude check against itself
                if (AddedOrModifiedEntities<Tag>().Any(x => !ReferenceEquals(x, tagToCheck) && x.Slug == tagToCheck.Slug)
                    || Tags.AsNoTracking().Any(x => x.TagId != tagToCheck.TagId && x.Slug == tagToCheck.Slug))
                    throw DuplicateSlugException(tagToCheck);
            }
        }

        private async Task CheckTagSlugsAreUniqueAsync(CancellationToken cancellationToken)
        {
            foreach (var tagToCheck in AddedOrModifiedEntities<Tag>())
            {
                if (AddedOrModifiedEntities<Tag>().Any(x => !ReferenceEquals(x, tagToCheck) && x.Slug == tagToCheck.Slug)
                    || await Tags.AsNoTracking().AnyAsync(x => x.TagId != tagToCheck.TagId && x.Slug == tagToCheck.Slug, cancellationToken))
                    throw DuplicateSlugException(tagToCheck);
            }
        }

        private List<T> AddedOrModifiedEntities<T>() where T : class
        {
            return ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                .Select(e => e.Entity)
                .OfType<T>()
                .ToList();
        }

        private static ValidationException DuplicateSlugException(Tag tag)
        {
            return new ValidationException(
                new ValidationResult(
                    string.Format("The Slug on tag '{0}' must be unique and is already being used.", tag.Name),
                    new[] { nameof(Tag.Slug) }),
                null, tag);
        }

    }
}
