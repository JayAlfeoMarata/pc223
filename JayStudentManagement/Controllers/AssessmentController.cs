using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class AssessmentController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        private bool IsNotAdmin()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Admin";
        }

        public ActionResult Index()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Fee Assessment";
            return View();
        }

        // 1. Get List of Students for Dropdown
        [HttpGet]
        public JsonResult GetStudents()
        {
            if (IsNotAdmin()) return Json(null);

            var list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = "SELECT StudentID, FullName, SchoolYear FROM tbl_students ORDER BY FullName";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(new { ID = r["StudentID"].ToString(), Name = $"{r["FullName"]} ({r["SchoolYear"]})" });
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // 2. The Engine: Fetch Student Data + Fee Matrix + Scholarship + Discounts
        [HttpGet]
        public JsonResult GetAssessmentData(string studentId)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // Get Student Basic Info
                int courseId = 0, units = 0;
                string schoolYear = "";
                decimal scholarshipPercent = 0;

                string stuQuery = @"
                    SELECT s.CourseID, s.SchoolYear, s.EnrolledUnits, ISNULL(sch.DiscountPercent, 0) AS SchPercent 
                    FROM tbl_students s
                    LEFT JOIN tbl_scholarships sch ON s.ScholarshipID = sch.ScholarshipID
                    WHERE s.StudentID = @id";

                using (SqlCommand cmd = new SqlCommand(stuQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return Json(new { success = false, message = "Student not found." }, JsonRequestBehavior.AllowGet);
                        courseId = Convert.ToInt32(r["CourseID"]);
                        schoolYear = r["SchoolYear"].ToString();
                        units = Convert.ToInt32(r["EnrolledUnits"]);
                        scholarshipPercent = Convert.ToDecimal(r["SchPercent"]);
                    }
                }

                // Get Fee Matrix for that Course + SY
                decimal tuition = 0, reg = 0, misc = 0, lab = 0;
                bool matrixFound = false;
                string matrixQuery = "SELECT TuitionPerUnit, RegFee, MiscFee, LabFee FROM tbl_fee_matrix WHERE CourseID = @cId AND SchoolYear = @sy";
                using (SqlCommand cmd = new SqlCommand(matrixQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@cId", courseId);
                    cmd.Parameters.AddWithValue("@sy", schoolYear);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            matrixFound = true;
                            tuition = Convert.ToDecimal(r["TuitionPerUnit"]);
                            reg = Convert.ToDecimal(r["RegFee"]);
                            misc = Convert.ToDecimal(r["MiscFee"]);
                            lab = Convert.ToDecimal(r["LabFee"]);
                        }
                    }
                }

                if (!matrixFound) return Json(new { success = false, message = $"No Fee Matrix found for Course ID {courseId} in SY {schoolYear}." }, JsonRequestBehavior.AllowGet);

                // Get Active Discounts for dropdown
                var discounts = new List<object>();
                using (SqlCommand cmd = new SqlCommand("SELECT DiscountID, DiscountName, DiscountPercent FROM tbl_discounts", conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) discounts.Add(new { ID = r["DiscountID"], Name = r["DiscountName"].ToString(), Percent = r["DiscountPercent"] });

                return Json(new
                {
                    success = true,
                    schoolYear = schoolYear,
                    units = units,
                    scholarshipPercent = scholarshipPercent,
                    matrix = new { tuition, reg, misc, lab },
                    discounts = discounts
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // 3. Save Final Assessment
        [HttpPost]
        public JsonResult SaveAssessment(string studentId, string schoolYear, decimal gross, decimal schDed, decimal discDed, decimal net)
        {
            if (IsNotAdmin()) return Json(new { success = false });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // Prevent Duplicate Assessment for same SY
                using (SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM tbl_assessments WHERE StudentID = @id AND SchoolYear = @sy", conn))
                {
                    checkCmd.Parameters.AddWithValue("@id", studentId);
                    checkCmd.Parameters.AddWithValue("@sy", schoolYear);
                    if ((int)checkCmd.ExecuteScalar() > 0)
                        return Json(new { success = false, message = "Student is already assessed for this School Year." });
                }

                // Insert Assessment
                string query = @"INSERT INTO tbl_assessments 
                    (StudentID, SchoolYear, GrossTotal, ScholarshipDeduction, DiscountDeduction, NetTotal, AssessmentDate) 
                    VALUES (@id, @sy, @gross, @schDed, @discDed, @net, GETDATE())";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", studentId);
                    cmd.Parameters.AddWithValue("@sy", schoolYear);
                    cmd.Parameters.AddWithValue("@gross", gross);
                    cmd.Parameters.AddWithValue("@schDed", schDed);
                    cmd.Parameters.AddWithValue("@discDed", discDed);
                    cmd.Parameters.AddWithValue("@net", net);
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, message = "Assessment Saved Successfully!" });
            }
        }
    }
}