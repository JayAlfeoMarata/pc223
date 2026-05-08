using System;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class AuthController : Controller
    {
        // Connection string from Web.config
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        // GET: /Auth/Login
        public ActionResult Login()
        {
            // If already logged in, redirect them away from login page
            if (Session["UserID"] != null)
            {
                if (Session["Role"].ToString() == "Admin") return RedirectToAction("Dashboard", "Admin");
                if (Session["Role"].ToString() == "Student") return RedirectToAction("Dashboard", "Student");
            }
            return View();
        }

        // POST: /Auth/Authenticate (AJAX ONLY)
        [HttpPost]
        public JsonResult Authenticate(string username, string password)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    // Raw ADO.NET, basic parameterization to prevent breaking quotes
                    string query = "SELECT UserID, Role, FullName FROM tbl_users WHERE Username = @user AND Password = @pass";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", username);
                        cmd.Parameters.AddWithValue("@pass", password); // Plain text check

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Set manual sessions
                                Session["UserID"] = reader["UserID"].ToString();
                                Session["Role"] = reader["Role"].ToString();
                                Session["FullName"] = reader["FullName"].ToString();

                                string redirectUrl = Session["Role"].ToString() == "Admin" ? "/Admin/Dashboard" : "/Student/Dashboard";

                                return Json(new { success = true, redirect = redirectUrl });
                            }
                            else
                            {
                                return Json(new { success = false, message = "Invalid Username or Password." });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Database Error: " + ex.Message });
            }
        }

        // GET: /Auth/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Auth");
        }
    }
}