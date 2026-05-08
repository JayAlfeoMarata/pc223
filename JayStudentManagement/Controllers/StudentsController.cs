using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class StudentsController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        private bool IsNotAdmin()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Admin";
        }

        // GET: /Students/Index
        public ActionResult Index()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Students";
            return View();
        }

        // GET: /Students/ListStudents
        [HttpGet]
        public JsonResult ListStudents()
        {
            if (IsNotAdmin()) return Json(new { error = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            List<object> list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = @"
                    SELECT s.StudentID, s.FullName, c.CourseCode, s.YearLevel, 
                           s.SchoolYear, s.EnrolledUnits, 
                           ISNULL(sch.ScholarshipName, 'None') AS ScholarshipName
                    FROM tbl_students s
                    INNER JOIN tbl_courses c ON s.CourseID = c.CourseID
                    LEFT JOIN tbl_scholarships sch ON s.ScholarshipID = sch.ScholarshipID
                    ORDER BY s.FullName ASC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                StudentID = reader["StudentID"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                CourseCode = reader["CourseCode"].ToString(),
                                YearLevel = reader["YearLevel"],
                                SchoolYear = reader["SchoolYear"].ToString(),
                                EnrolledUnits = reader["EnrolledUnits"],
                                ScholarshipName = reader["ScholarshipName"].ToString()
                            });
                        }
                    }
                }
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // POST: /Students/Register
        [HttpPost]
        public JsonResult Register(string studentId, string fullName, int courseId, int yearLevel, string schoolYear, int units, int? scholarshipId)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // First check if StudentID already exists to prevent crash
                using (SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM tbl_students WHERE StudentID = @id", conn))
                {
                    checkCmd.Parameters.AddWithValue("@id", studentId);
                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        return Json(new { success = false, message = "Student ID already exists." });
                    }
                }

                // BEGIN SQL TRANSACTION
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    // 1. Insert into tbl_users (Username = ID, Password = ID, Role = Student)
                    string userQuery = "INSERT INTO tbl_users (Username, Password, Role, FullName) VALUES (@user, @pass, 'Student', @fname)";
                    using (SqlCommand cmd1 = new SqlCommand(userQuery, conn, transaction))
                    {
                        cmd1.Parameters.AddWithValue("@user", studentId);
                        cmd1.Parameters.AddWithValue("@pass", studentId); // Plain text per rules
                        cmd1.Parameters.AddWithValue("@fname", fullName);
                        cmd1.ExecuteNonQuery();
                    }

                    // 2. Insert into tbl_students
                    string studentQuery = @"INSERT INTO tbl_students 
                        (StudentID, FullName, CourseID, YearLevel, SchoolYear, EnrolledUnits, ScholarshipID) 
                        VALUES (@id, @fname, @cId, @yl, @sy, @units, @schId)";

                    using (SqlCommand cmd2 = new SqlCommand(studentQuery, conn, transaction))
                    {
                        cmd2.Parameters.AddWithValue("@id", studentId);
                        cmd2.Parameters.AddWithValue("@fname", fullName);
                        cmd2.Parameters.AddWithValue("@cId", courseId);
                        cmd2.Parameters.AddWithValue("@yl", yearLevel);
                        cmd2.Parameters.AddWithValue("@sy", schoolYear);
                        cmd2.Parameters.AddWithValue("@units", units);

                        // Handle Nullable Scholarship
                        if (scholarshipId.HasValue && scholarshipId.Value > 0)
                            cmd2.Parameters.AddWithValue("@schId", scholarshipId.Value);
                        else
                            cmd2.Parameters.AddWithValue("@schId", DBNull.Value);

                        cmd2.ExecuteNonQuery();
                    }

                    // IF BOTH SUCCEED -> COMMIT
                    transaction.Commit();
                    return Json(new { success = true });
                }
                catch (Exception ex)
                {
                    // IF EITHER FAILS -> ROLLBACK
                    transaction.Rollback();
                    return Json(new { success = false, message = "Transaction Failed: " + ex.Message });
                }
            }
        }

        // Helper: Get Dropdown Data for Form
        [HttpGet]
        public JsonResult GetFormData()
        {
            if (IsNotAdmin()) return Json(null);

            var courses = new List<object>();
            var scholarships = new List<object>();

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT CourseID, CourseCode FROM tbl_courses", conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) courses.Add(new { ID = r["CourseID"], Name = r["CourseCode"] });

                using (SqlCommand cmd = new SqlCommand("SELECT ScholarshipID, ScholarshipName FROM tbl_scholarships", conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) scholarships.Add(new { ID = r["ScholarshipID"], Name = r["ScholarshipName"] });
            }

            return Json(new { courses = courses, scholarships = scholarships }, JsonRequestBehavior.AllowGet);
        }
        // POST: /Students/Update
        [HttpPost]
        public JsonResult Update(string studentId, string fullName, int courseId, int yearLevel, string schoolYear, int units, int? scholarshipId)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // 1. Update tbl_students
                    string studentQuery = @"UPDATE tbl_students 
                        SET FullName = @fname, CourseID = @cId, YearLevel = @yl, 
                            SchoolYear = @sy, EnrolledUnits = @units, ScholarshipID = @schId 
                        WHERE StudentID = @id";

                    using (SqlCommand cmd = new SqlCommand(studentQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        cmd.Parameters.AddWithValue("@fname", fullName);
                        cmd.Parameters.AddWithValue("@cId", courseId);
                        cmd.Parameters.AddWithValue("@yl", yearLevel);
                        cmd.Parameters.AddWithValue("@sy", schoolYear);
                        cmd.Parameters.AddWithValue("@units", units);

                        if (scholarshipId.HasValue && scholarshipId.Value > 0)
                            cmd.Parameters.AddWithValue("@schId", scholarshipId.Value);
                        else
                            cmd.Parameters.AddWithValue("@schId", DBNull.Value);

                        cmd.ExecuteNonQuery();
                    }

                    // 2. Also update their FullName in tbl_users to keep them synced
                    string userQuery = "UPDATE tbl_users SET FullName = @fname WHERE Username = @id AND Role = 'Student'";
                    using (SqlCommand cmdUser = new SqlCommand(userQuery, conn))
                    {
                        cmdUser.Parameters.AddWithValue("@id", studentId);
                        cmdUser.Parameters.AddWithValue("@fname", fullName);
                        cmdUser.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Update Failed: " + ex.Message });
            }
        }

        // POST: /Students/Delete
        [HttpPost]
        public JsonResult Delete(string studentId)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();
                try
                {
                    // 1. Delete from tbl_students
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM tbl_students WHERE StudentID = @id", conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Delete from tbl_users
                    using (SqlCommand cmdUser = new SqlCommand("DELETE FROM tbl_users WHERE Username = @id AND Role = 'Student'", conn, transaction))
                    {
                        cmdUser.Parameters.AddWithValue("@id", studentId);
                        cmdUser.ExecuteNonQuery();
                    }

                    transaction.Commit();
                    return Json(new { success = true });
                }
                catch (Exception)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "Cannot delete student. They likely have assessments or payments tied to them." });
                }
            }
        }
    }
}