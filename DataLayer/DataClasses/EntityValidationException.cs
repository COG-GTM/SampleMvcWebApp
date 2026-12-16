using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using StatusGeneric;

namespace DataLayer.DataClasses
{
    /// <summary>
    /// Thrown by <see cref="SampleWebAppDb"/>.SaveChanges when an added/modified entity fails validation.
    /// This replaces EF6's DbEntityValidationException, as EF Core does not validate entities on save.
    /// </summary>
    public class EntityValidationException : Exception
    {
        public IReadOnlyList<ValidationResult> ValidationResults { get; }

        public EntityValidationException(IEnumerable<ValidationResult> validationResults)
            : this(validationResults.ToList()) { }

        private EntityValidationException(List<ValidationResult> validationResults)
            : base("Entity validation failed: " + string.Join(" ", validationResults.Select(x => x.ErrorMessage)))
        {
            ValidationResults = validationResults;
        }

        public IStatusGeneric ToStatus()
        {
            var status = new StatusGenericHandler();
            status.AddValidationResults(ValidationResults);
            return status;
        }
    }
}
