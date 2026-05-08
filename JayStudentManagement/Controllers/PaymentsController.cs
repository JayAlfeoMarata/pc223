using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class PaymentsController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        private bool IsNotAdmin()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Admin";
        }

        public ActionResult Index()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Payments";
            return View();
        }

        // 1. Get List of Assessed Students Only (No point paying if not assessed)
        [HttpGet]
        public JsonResult GetAssessedStudents()
        {
            if (IsNotAdmin()) return Json(null);

            var list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = @"
                    SELECT DISTINCT s.StudentID, s.FullName 
                    FROM tbl_students s
                    INNER JOIN tbl_assessments a ON s.StudentID = a.StudentID
                    ORDER BY s.FullName";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(new { ID = r["StudentID"].ToString(), Name = r["FullName"].ToString() });
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // 2. Fetch Student Balance
        [HttpGet]
        public JsonResult GetStudentBalance(string studentId)
        {
            if (IsNotAdmin()) return Json(new { success = false });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                // Get Total Assessed vs Total Paid
                string query = @"
                    SELECT a.NetTotal, ISNULL(SUM(p.Amount), 0) AS TotalPaid
                    FROM tbl_assessments a
                    LEFT JOIN tbl_payments p ON a.StudentID = p.StudentID
                    WHERE a.StudentID = @id
                    GROUP BY a.NetTotal";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            decimal assessed = Convert.ToDecimal(r["NetTotal"]);
                            decimal paid = Convert.ToDecimal(r["TotalPaid"]);
                            decimal balance = assessed - paid;

                            return Json(new { success = true, assessed, paid, balance }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }
            }
            return Json(new { success = false, message = "Assessment not found." }, JsonRequestBehavior.AllowGet);
        }

        // 3. Process Payment with strict validation
        [HttpPost]
        public JsonResult SavePayment(string studentId, string term, decimal amount)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            if (amount <= 0) return Json(new { success = false, message = "Amount must be greater than zero." });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. Double check balance on the backend
                decimal assessed = 0, paid = 0;
                string checkQuery = @"
                    SELECT a.NetTotal, ISNULL(SUM(p.Amount), 0) AS TotalPaid
                    FROM tbl_assessments a
                    LEFT JOIN tbl_payments p ON a.StudentID = p.StudentID
                    WHERE a.StudentID = @id
                    GROUP BY a.NetTotal";

                using (SqlCommand cmd = new SqlCommand(checkQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            assessed = Convert.ToDecimal(r["NetTotal"]);
                            paid = Convert.ToDecimal(r["TotalPaid"]);
                        }
                        else
                        {
                            return Json(new { success = false, message = "No assessment found." });
                        }
                    }
                }

                decimal remaining = assessed - paid;

                // 2. BACKEND VALIDATION RULES
                if (remaining <= 0)
                    return Json(new { success = false, message = "Account is already fully paid." });

                if (amount > remaining)
                    return Json(new { success = false, message = $"Overpayment rejected. Maximum allowed payment is {remaining.ToString("0.00")}." });

                // 3. Insert Payment
                string insertQuery = @"
                    INSERT INTO tbl_payments (StudentID, Term, Amount, PaymentDate, ReceivedBy) 
                    VALUES (@id, @term, @amt, GETDATE(), @cashier)";

                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    cmd.Parameters.AddWithValue("@term", term);
                    cmd.Parameters.AddWithValue("@amt", amount);
                    cmd.Parameters.AddWithValue("@cashier", Session["FullName"].ToString()); // Audit trail
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, message = "Payment recorded successfully!" });
            }
        }
    }
}