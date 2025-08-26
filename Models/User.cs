using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UserManagementAPI.Models
{
    public class User : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "First name must be between 1 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "First name can only contain letters, spaces, hyphens, and apostrophes")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "Last name must be between 1 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "Last name can only contain letters, spaces, hyphens, and apostrophes")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [StringLength(100, MinimumLength = 5, ErrorMessage = "Email must be between 5 and 100 characters")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters")]
        [RegularExpression(@"^[\+]?[0-9\-\(\)\s]+$", ErrorMessage = "Invalid phone number format")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Department is required")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Department must be between 2 and 50 characters")]
        public string Department { get; set; } = string.Empty;

        [Required(ErrorMessage = "Position is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Position must be between 2 and 100 characters")]
        public string Position { get; set; } = string.Empty;

        [Column(TypeName = "date")]
        [DataType(DataType.Date)]
        public DateTime? HireDate { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedDate { get; set; }

        // Version for concurrency control
        [Timestamp]
        public byte[]? RowVersion { get; set; }

        // Full name property for convenience
        [NotMapped]
        public string FullName => $"{FirstName?.Trim()} {LastName?.Trim()}".Trim();

        // Custom validation logic
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            // Validate hire date is not in the future
            if (HireDate.HasValue && HireDate.Value > DateTime.Today)
            {
                results.Add(new ValidationResult(
                    "Hire date cannot be in the future",
                    new[] { nameof(HireDate) }));
            }

            // Validate hire date is not too far in the past (e.g., before 1900)
            if (HireDate.HasValue && HireDate.Value < new DateTime(1900, 1, 1))
            {
                results.Add(new ValidationResult(
                    "Hire date cannot be before year 1900",
                    new[] { nameof(HireDate) }));
            }

            // Validate name consistency
            if (!string.IsNullOrEmpty(FirstName) && FirstName.Trim().Length == 0)
            {
                results.Add(new ValidationResult(
                    "First name cannot be only whitespace",
                    new[] { nameof(FirstName) }));
            }

            if (!string.IsNullOrEmpty(LastName) && LastName.Trim().Length == 0)
            {
                results.Add(new ValidationResult(
                    "Last name cannot be only whitespace",
                    new[] { nameof(LastName) }));
            }

            return results;
        }

        // Method to sanitize input data
        public void SanitizeInputs()
        {
            FirstName = FirstName?.Trim() ?? string.Empty;
            LastName = LastName?.Trim() ?? string.Empty;
            Email = Email?.Trim().ToLowerInvariant() ?? string.Empty;
            PhoneNumber = PhoneNumber?.Trim();
            Department = Department?.Trim() ?? string.Empty;
            Position = Position?.Trim() ?? string.Empty;
        }
    }
}
