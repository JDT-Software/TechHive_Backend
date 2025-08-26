using UserManagementAPI.Models;

namespace UserManagementAPI.Data
{
    public static class DataSeeder
    {
        public static void SeedData(UserContext context)
        {
            // Check if data already exists
            if (context.Users.Any())
            {
                return; // Database has been seeded
            }

            var users = new List<User>
            {
                new User
                {
                    FirstName = "John",
                    LastName = "Doe",
                    Email = "john.doe@techhive.com",
                    PhoneNumber = "+1-555-0101",
                    Department = "IT",
                    Position = "Software Developer",
                    HireDate = new DateTime(2023, 1, 15),
                    IsActive = true
                },
                new User
                {
                    FirstName = "Jane",
                    LastName = "Smith",
                    Email = "jane.smith@techhive.com",
                    PhoneNumber = "+1-555-0102",
                    Department = "HR",
                    Position = "HR Manager",
                    HireDate = new DateTime(2022, 3, 20),
                    IsActive = true
                },
                new User
                {
                    FirstName = "Mike",
                    LastName = "Johnson",
                    Email = "mike.johnson@techhive.com",
                    PhoneNumber = "+1-555-0103",
                    Department = "IT",
                    Position = "System Administrator",
                    HireDate = new DateTime(2023, 6, 10),
                    IsActive = true
                },
                new User
                {
                    FirstName = "Sarah",
                    LastName = "Wilson",
                    Email = "sarah.wilson@techhive.com",
                    PhoneNumber = "+1-555-0104",
                    Department = "Finance",
                    Position = "Financial Analyst",
                    HireDate = new DateTime(2022, 11, 8),
                    IsActive = true
                },
                new User
                {
                    FirstName = "David",
                    LastName = "Brown",
                    Email = "david.brown@techhive.com",
                    PhoneNumber = "+1-555-0105",
                    Department = "IT",
                    Position = "DevOps Engineer",
                    HireDate = new DateTime(2023, 4, 12),
                    IsActive = false // Inactive user for testing
                },
                new User
                {
                    FirstName = "Lisa",
                    LastName = "Garcia",
                    Email = "lisa.garcia@techhive.com",
                    PhoneNumber = "+1-555-0106",
                    Department = "Marketing",
                    Position = "Marketing Coordinator",
                    HireDate = new DateTime(2023, 8, 25),
                    IsActive = true
                }
            };

            context.Users.AddRange(users);
            context.SaveChanges();
        }
    }
}