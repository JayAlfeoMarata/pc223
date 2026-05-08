using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class ReportsController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        private bool IsNotAdmin()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Admin";
        }

        public ActionResult Ledger()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Student Ledger";
            return View();
        }

        [HttpGet]
        public JsonResult GetLedgerData(string studentId)
        {
            if (IsNotAdmin()) return Json(new { success = false });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. Get Assessment Info
                decimal gross = 0, schDed = 0, discDed = 0, net = 0;
                string sy = "", dateAssessed = "";

                string assessQuery = "SELECT SchoolYear, GrossTotal, ScholarshipDeduction, DiscountDeduction, NetTotal, AssessmentDate FROM tbl_assessments WHERE StudentID = @id";
                using (SqlCommand cmd = new SqlCommand(assessQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            sy = r["SchoolYear"].ToString();
                            gross = Convert.ToDecimal(r["GrossTotal"]);
                            schDed = Convert.ToDecimal(r["ScholarshipDeduction"]);
                            discDed = Convert.ToDecimal(r["DiscountDeduction"]);
                            net = Convert.ToDecimal(r["NetTotal"]);
                            dateAssessed = Convert.ToDateTime(r["AssessmentDate"]).ToString("MMM dd, yyyy");
                        }
                        else
                        {
                            return Json(new { success = false, message = "No assessment found for this student." }, JsonRequestBehavior.AllowGet);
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
                    summary = new { sy, dateAssessed, gross, schDed, discDed, net, totalPaid, balance },
                    payments = payments
                }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}