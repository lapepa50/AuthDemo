using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AuthDemo.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AuthDemo.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly IWebHostEnvironment _environment; // used to get the path to the users.json file
        private readonly PasswordHasher<User> _passwordHasher = new(); // used to verify the password hash stored in the users.json file

        public LoginModel(IWebHostEnvironment environment) // constructor injection to get the IWebHostEnvironment instance
        {
            _environment = environment;
        }

        [BindProperty]
        public LoginInput Input { get; set; } = new(); // used to bind the form input values to this property

        [BindProperty]
        public string? ReturnUrl { get; set; } // used to redirect the user back to the page they were trying to access before being redirected to the login page

        public void OnGet(string? returnUrl = null) 
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync() // handles the form submission when the user clicks the login button
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var usersPath = Path.Combine(_environment.ContentRootPath, "data", "users.json"); // get the path to the users.json file
            var usersJson = await System.IO.File.ReadAllTextAsync(usersPath); // read the contents of the users.json file
            var users = JsonSerializer.Deserialize<List<User>>(usersJson) // deserialize the JSON data into a list of User objects
                ?? throw new InvalidDataException("The users data file does not contain a valid user list."); // throw an exception if the users.json file does not contain a valid user list
            var user = users.FirstOrDefault(candidate => // find the user with the matching username (case-insensitive)
                string.Equals(candidate.Username, Input.Username, StringComparison.OrdinalIgnoreCase));

            if (user is null || _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, Input.Password) == PasswordVerificationResult.Failed) // verify the password hash stored in the users.json file against the password entered by the user
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return Page();
            }

            var claims = new[] // create a list of claims for the authenticated user
            {
                new Claim(ClaimTypes.NameIdentifier, user.Username),
                new Claim(ClaimTypes.Name, user.Username)
            };
            var identity = new ClaimsIdentity(claims, "Cookies"); // create a claims identity for the authenticated user
            await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(identity)); // sign in the user and create a cookie for the authenticated user

            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Admin"); // redirect the user back to the page they were trying to access before being redirected to the login page, or to the /Admin page if no return URL is specified
        }

        public class LoginInput
        {
            [Required]
            public string Username { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }
    }
}
