#region licence
// The MIT License (MIT)
// 
// Filename: Tag.cs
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
using Microsoft.EntityFrameworkCore;

namespace DataLayer.DataClasses.Concrete
{
    public class Tag : IValidatableObject
    {
        [UIHint("HiddenInput")]
        public int TagId { get; set; }

        [MaxLength(64)]
        [Required]
        [RegularExpression(@"\w*", ErrorMessage = "The slug must not contain spaces or non-alphanumeric characters.")]
        public string Slug { get; set; }

        [MaxLength(128)]
        [Required]
        public string Name { get; set; }

        public ICollection<Post> Posts { get; set; }

        public override string ToString()
        {
            return string.Format("TagId: {0}, Name: {1}, Slug: {2}", TagId, Name, Slug);
        }

        /// <summary>
        /// This checks the uniqueness of the Slug (note: because we may alter a Tag we need to exclude check against itself).
        /// The DbContext is provided by SaveChangesWithChecking or by EfCore.GenericServices' validate on save.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (validationContext.GetService(typeof(DbContext)) is DbContext context
                && (context.Set<Tag>().Any(x => x.TagId != TagId && x.Slug == Slug)
                    || context.ChangeTracker.Entries<Tag>().Any(e => !ReferenceEquals(e.Entity, this)
                        && (e.State == EntityState.Added || e.State == EntityState.Modified)
                        && e.Entity.Slug == Slug)))
                yield return new ValidationResult(
                    string.Format("The Slug on tag '{0}' must be unique and is already being used.", Name),
                    new[] { nameof(Slug) });
        }
    }
}
