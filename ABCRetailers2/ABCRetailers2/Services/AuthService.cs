using System.Data.SqlClient;
using ABCRetailers2.Models;
using BCrypt.Net;

namespace ABCRetailers2.Services
{
    public class AuthService : IAuthService
    {
        private readonly string _connectionString;

        public AuthService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("AzureSQL");
        }

        public async Task<User> AuthenticateAsync(string username, string password)
        {
            // TEMPORARY: Hardcoded admin login for testing
            if (username == "admin" && password == "admin123")
            {
                Console.WriteLine("TEMPORARY: Using hardcoded admin login");
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM AuthUsers WHERE Username = 'admin'";
                using var command = new SqlCommand(query, connection);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return new User
                    {
                        UserId = (Guid)reader["UserId"],
                        Username = reader["Username"].ToString(),
                        Email = reader["Email"].ToString(),
                        FirstName = reader["FirstName"].ToString(),
                        LastName = reader["LastName"].ToString(),
                        Role = reader["Role"].ToString(),
                        CreatedDate = (DateTime)reader["CreatedDate"],
                        IsActive = (bool)reader["IsActive"]
                    };
                }
            }

            // Normal authentication for other users
            using var connection2 = new SqlConnection(_connectionString);
            await connection2.OpenAsync();

            var query2 = "SELECT * FROM AuthUsers WHERE Username = @Username AND IsActive = 1";
            using var command2 = new SqlCommand(query2, connection2);
            command2.Parameters.AddWithValue("@Username", username);

            using var reader2 = await command2.ExecuteReaderAsync();
            if (await reader2.ReadAsync())
            {
                var storedHash = reader2["PasswordHash"].ToString();
                if (BCrypt.Net.BCrypt.Verify(password, storedHash))
                {
                    return new User
                    {
                        UserId = (Guid)reader2["UserId"],
                        Username = reader2["Username"].ToString(),
                        Email = reader2["Email"].ToString(),
                        FirstName = reader2["FirstName"].ToString(),
                        LastName = reader2["LastName"].ToString(),
                        Role = reader2["Role"].ToString(),
                        CreatedDate = (DateTime)reader2["CreatedDate"],
                        IsActive = (bool)reader2["IsActive"]
                    };
                }
            }

            return null;
        }

        public async Task<User> RegisterAsync(RegisterRequest request)
        {
            if (await UserExistsAsync(request.Username, request.Email))
                throw new Exception("Username or email already exists");

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var userId = Guid.NewGuid();
            var query = @"INSERT INTO AuthUsers (UserId, Username, Email, PasswordHash, FirstName, LastName, Role, CreatedDate, IsActive) 
                         VALUES (@UserId, @Username, @Email, @PasswordHash, @FirstName, @LastName, 'Customer', @CreatedDate, 1)";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@Username", request.Username);
            command.Parameters.AddWithValue("@Email", request.Email);
            command.Parameters.AddWithValue("@PasswordHash", BCrypt.Net.BCrypt.HashPassword(request.Password));
            command.Parameters.AddWithValue("@FirstName", request.FirstName);
            command.Parameters.AddWithValue("@LastName", request.LastName);
            command.Parameters.AddWithValue("@CreatedDate", DateTime.UtcNow);

            var result = await command.ExecuteNonQueryAsync();

            if (result > 0)
            {
                return new User
                {
                    UserId = userId,
                    Username = request.Username,
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Role = "Customer",
                    CreatedDate = DateTime.UtcNow,
                    IsActive = true
                };
            }
            throw new Exception("Registration failed");
        }

        public async Task<bool> UserExistsAsync(string username, string email)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM AuthUsers WHERE Username = @Username OR Email = @Email";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@Email", email);

            var count = (int)await command.ExecuteScalarAsync();
            return count > 0;
        }

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT * FROM AuthUsers WHERE UserId = @UserId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    UserId = (Guid)reader["UserId"],
                    Username = reader["Username"].ToString(),
                    Email = reader["Email"].ToString(),
                    FirstName = reader["FirstName"].ToString(),
                    LastName = reader["LastName"].ToString(),
                    Role = reader["Role"].ToString(),
                    CreatedDate = (DateTime)reader["CreatedDate"],
                    IsActive = (bool)reader["IsActive"]
                };
            }
            return null;
        }
        public async Task<bool> CreateAdminUserAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Check if admin already exists
            var checkQuery = "SELECT COUNT(*) FROM AuthUsers WHERE Username = 'admin'";
            using var checkCommand = new SqlCommand(checkQuery, connection);
            var adminExists = (int)await checkCommand.ExecuteScalarAsync() > 0;

            if (adminExists)
            {
                Console.WriteLine("Admin user already exists");
                return true;
            }

            try
            {
                // Create admin user with properly hashed password
                var query = @"INSERT INTO AuthUsers (UserId, Username, Email, PasswordHash, FirstName, LastName, Role, CreatedDate, IsActive) 
                     VALUES (@UserId, @Username, @Email, @PasswordHash, @FirstName, @LastName, @Role, @CreatedDate, 1)";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@UserId", Guid.NewGuid());
                command.Parameters.AddWithValue("@Username", "admin");
                command.Parameters.AddWithValue("@Email", "admin@abcretailers.com");
                command.Parameters.AddWithValue("@PasswordHash", BCrypt.Net.BCrypt.HashPassword("admin123"));
                command.Parameters.AddWithValue("@FirstName", "System");
                command.Parameters.AddWithValue("@LastName", "Administrator");
                command.Parameters.AddWithValue("@Role", "Admin");
                command.Parameters.AddWithValue("@CreatedDate", DateTime.UtcNow);

                var result = await command.ExecuteNonQueryAsync();

                if (result > 0)
                {
                    Console.WriteLine("Admin user created successfully!");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating admin user: {ex.Message}");
            }

            return false;
        }

        public async Task DebugAdminLoginAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            Console.WriteLine("=== DEBUG ADMIN LOGIN ===");

            // Check if admin user exists
            var query = "SELECT UserId, Username, PasswordHash, Role FROM AuthUsers WHERE Username = 'admin'";
            using var command = new SqlCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var storedHash = reader["PasswordHash"].ToString();
                var username = reader["Username"].ToString();
                var role = reader["Role"].ToString();

                Console.WriteLine($"Admin user found: {username}");
                Console.WriteLine($"Role: {role}");
                Console.WriteLine($"Stored hash: {storedHash}");
                Console.WriteLine($"Hash length: {storedHash.Length}");

                // Test the hash with admin123
                bool isValid = BCrypt.Net.BCrypt.Verify("admin123", storedHash);
                Console.WriteLine($"BCrypt.Verify('admin123', storedHash): {isValid}");

                // Test with a new hash to see if BCrypt works
                string testHash = BCrypt.Net.BCrypt.HashPassword("admin123");
                bool testValid = BCrypt.Net.BCrypt.Verify("admin123", testHash);
                Console.WriteLine($"Test BCrypt works: {testValid}");
                Console.WriteLine($"Test hash: {testHash}");
            }
            else
            {
                Console.WriteLine("No admin user found in database");
            }
            Console.WriteLine("=========================");
        }
    }
}
