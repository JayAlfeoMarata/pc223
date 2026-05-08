using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class StudentController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        private bool IsNotStudent()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Student";
        }

        public ActionResult Dashboard()
        {
            if (IsNotStudent()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "My Dashboard";
            return View();
        }

        [HttpGet]
        public JsonResult GetMyData()
        {
            if (IsNotStudent()) return Json(new { success = false, message = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            string userId = Session["UserID"].ToString();

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. Get Student Basic Info & Assessment Totals
                string studentId = "";
                string course = "", sy = "";
                int yearLevel = 0, units = 0;
                decimal netAssessed = 0, totalPaid = 0;
                bool isAssessed = false;

                string profileQuery = @"
                    SELECT s.StudentID, c.CourseCode, s.YearLevel, s.SchoolYear, s.EnrolledUnits,
                           ISNULL(a.NetTotal, 0) AS NetTotal
                    FROM tbl_users u
                    INNER JOIN tbl_students s ON u.Username = s.StudentID
                    LEFT JOIN tbl_courses c ON s.CourseID = c.CourseID
                    LEFT JOIN tbl_assessments a ON s.StudentID = a.StudentID AND s.SchoolYear = a.SchoolYear
                    WHERE u.UserID = @uid";

                using (SqlCommand cmd = new SqlCommand(profileQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            studentId = r["StudentID"].ToString();
                            course = r["CourseCode"].ToString();
                            yearLevel = Convert.ToInt32(r["YearLevel"]);
                            sy = r["SchoolYear"].ToString();
                            units = Convert.ToInt32(r["EnrolledUnits"]);

                            if (r["NetTotal"] != DBNull.Value && Convert.ToDecimal(r["NetTotal"]) > 0)
                            {
                                isAssessed = true;
                                netAssessed = Convert.ToDecimal(r["NetTotal"]);
                            }
                        }
                        else
                        {
                            return Json(new { success = false, message = "Student record not found." }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }

                // 2. Get Payments
                var payments = new List<object>();
                string payQuery = "SELECT PaymentID, Term, Amount, PaymentDate FROM tbl_payments WHERE StudentID = @sid ORDER BY PaymentDate DESC";

                using (SqlCommand cmd = new SqlCommand(payQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@sid", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            decimal amt = Convert.ToDecimal(r["Amount"]);
                            totalPaid += amt;
                            payments.Add(new
                            {
                                ReceiptNo = r["PaymentID"].ToString().PadLeft(6, '0'),
                                Term = r["Term"].ToString(),
                                Amount = amt,
                                Date = Convert.ToDateTime(r["PaymentDate"]).ToString("MMM dd, yyyy")
                            });
                        }
                    }
                }

                decimal balance = netAssessed - totalPaid;

                return Json(new
                {
                    success = true,
                    profile = new { studentId, course, yearLevel, sy, units },
                    financials = new { isAssessed, netAssessed, totalPaid, balance },
                    payments = payments
                }, JsonRequestBehavior.AllowGet);
            }
        }

        public ActionResult MyLedger()
        {
            if (IsNotStudent()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "My Ledger";
            return View();
        }

        [HttpGet]
        public JsonResult GetMyLedgerData()
        {
            if (IsNotStudent()) return Json(new { success = false });

            string userId = Session["UserID"].ToString();

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. Get Assessment Info using their Session UserID
                decimal gross = 0, schDed = 0, discDed = 0, net = 0;
                string sy = "", dateAssessed = "", studentId = "", studentName = "";

                string assessQuery = @"
                    SELECT a.SchoolYear, a.GrossTotal, a.ScholarshipDeduction, a.DiscountDeduction, a.NetTotal, a.AssessmentDate, u.Username AS StudentID, u.FullName
                    FROM tbl_users u
                    INNER JOIN tbl_assessments a ON u.Username = a.StudentID
                    WHERE u.UserID = @uid";

                using (SqlCommand cmd = new SqlCommand(assessQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            studentId = r["StudentID"].ToString();
                            studentName = r["FullName"].ToString();
                            sy = r["SchoolYear"].ToString();
                            gross = Convert.ToDecimal(r["GrossTotal"]);
                            schDed = Convert.ToDecimal(r["ScholarshipDeduction"]);
                            discDed = Convert.ToDecimal(r["DiscountDeduction"]);
                            net = Convert.ToDecimal(r["NetTotal"]);
                            dateAssessed = Convert.ToDateTime(r["AssessmentDate"]).ToString("MMM dd, yyyy");
                        }
                        else
                        {
                            return Json(new { success = false, message = "You have not been assessed for a school year yet." }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }

                // 2. Get All Payments
                var payments = new List<object>();
                decimal totalPaid = 0;
                string payQuery = "SELECT PaymentID, Term, Amount, PaymentDate, ReceivedBy FROM tbl_payments WHERE StudentID = @id ORDER BY PaymentDate ASC";
                using (SqlCommand cmd = new SqlCommand(payQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            decimal amt = Convert.ToDecimal(r["Amount"]);
                            totalPaid += amt;
                            payments.Add(new
                            {
                                ReceiptNo = r["PaymentID"].ToString().PadLeft(6, '0'),
                                Term = r["Term"].ToString(),
                                Amount = amt,
                                Date = Convert.ToDateTime(r["PaymentDate"]).ToString("MMM dd, yyyy"),
                                Cashier = r["ReceivedBy"].ToString()
                            });
                        }
                    }
                }

                decimal balance = net - totalPaid;

                return Json(new
                {
                    success = true,
                    summary = new { studentId, studentName, sy, dateAssessed, gross, schDed, discDed, net, totalPaid, balance },
                    payments = payments
                }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}