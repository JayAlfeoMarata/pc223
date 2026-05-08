using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace JayStudentManagement.Controllers
{
    public class AdminController : Controller
    {
        private string connString = ConfigurationManager.ConnectionStrings["JayDB"].ConnectionString;

        // --- SESSION GUARD HELPER ---
        private bool IsNotAdmin()
        {
            return Session["Role"] == null || Session["Role"].ToString() != "Admin";
        }

        // GET: /Admin/Dashboard
        public ActionResult Dashboard()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");

            ViewBag.Title = "Dashboard";
            return View(); // We will build this fully in Phase 8, but we need the view file to exist so the app doesn't crash on login
        }

        // GET: /Admin/Courses
        public ActionResult Courses()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");

            ViewBag.Title = "Course Management";
            return View();
        }

        // --- AJAX: GET LIST OF COURSES ---
        [HttpGet]
        public JsonResult ListCourses()
        {
            if (IsNotAdmin()) return Json(new { error = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            List<object> courses = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = "SELECT CourseID, CourseCode, CourseName FROM tbl_courses ORDER BY CourseCode ASC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            courses.Add(new
                            {
                                CourseID = reader["CourseID"],
                                CourseCode = reader["CourseCode"].ToString(),
                                CourseName = reader["CourseName"].ToString()
                            });
                        }
                    }
                }
            }
            return Json(courses, JsonRequestBehavior.AllowGet);
        }

        // --- AJAX: SAVE COURSE (INSERT OR UPDATE) ---
        [HttpPost]
        public JsonResult SaveCourse(int courseId, string courseCode, string courseName)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "";
                    if (courseId == 0) // INSERT
                    {
                        query = "INSERT INTO tbl_courses (CourseCode, CourseName) VALUES (@code, @name)";
                    }
                    else // UPDATE
                    {
                        query = "UPDATE tbl_courses SET CourseCode = @code, CourseName = @name WHERE CourseID = @id";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@code", courseCode);
                        cmd.Parameters.AddWithValue("@name", courseName);
                        if (courseId != 0) cmd.Parameters.AddWithValue("@id", courseId);

                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // --- AJAX: DELETE COURSE ---
        [HttpPost]
        public JsonResult DeleteCourse(int courseId)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    // Note: In real life, you'd check if students are using this course. We will keep it simple.
                    string query = "DELETE FROM tbl_courses WHERE CourseID = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", courseId);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Cannot delete course. It may be in use." });
            }
        }

        public ActionResult Scholarships()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Scholarships";
            return View();
        }

        [HttpGet]
        public JsonResult ListScholarships()
        {
            if (IsNotAdmin()) return Json(new { error = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            List<object> list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = "SELECT ScholarshipID, ScholarshipName, DiscountPercent FROM tbl_scholarships ORDER BY ScholarshipName";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                ScholarshipID = reader["ScholarshipID"],
                                ScholarshipName = reader["ScholarshipName"].ToString(),
                                DiscountPercent = reader["DiscountPercent"]
                            });
                        }
                    }
                }
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveScholarship(int id, string name, decimal percent)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = id == 0
                        ? "INSERT INTO tbl_scholarships (ScholarshipName, DiscountPercent) VALUES (@name, @percent)"
                        : "UPDATE tbl_scholarships SET ScholarshipName = @name, DiscountPercent = @percent WHERE ScholarshipID = @id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@percent", percent);
                        if (id != 0) cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteScholarship(int id)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "DELETE FROM tbl_scholarships WHERE ScholarshipID = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Cannot delete. It may be in use by a student." });
            }
        }

        public ActionResult Discounts()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Discounts";
            return View();
        }

        [HttpGet]
        public JsonResult ListDiscounts()
        {
            if (IsNotAdmin()) return Json(new { error = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            List<object> list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = "SELECT DiscountID, DiscountName, DiscountPercent FROM tbl_discounts ORDER BY DiscountName";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                DiscountID = reader["DiscountID"],
                                DiscountName = reader["DiscountName"].ToString(),
                                DiscountPercent = reader["DiscountPercent"]
                            });
                        }
                    }
                }
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveDiscount(int id, string name, decimal percent)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = id == 0
                        ? "INSERT INTO tbl_discounts (DiscountName, DiscountPercent) VALUES (@name, @percent)"
                        : "UPDATE tbl_discounts SET DiscountName = @name, DiscountPercent = @percent WHERE DiscountID = @id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@percent", percent);
                        if (id != 0) cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteDiscount(int id)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "DELETE FROM tbl_discounts WHERE DiscountID = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Cannot delete. It may be in use." });
            }
        }

        public ActionResult FeeMatrix()
        {
            if (IsNotAdmin()) return RedirectToAction("Login", "Auth");
            ViewBag.Title = "Fee Matrix";
            return View();
        }

        [HttpGet]
        public JsonResult ListFeeMatrix()
        {
            if (IsNotAdmin()) return Json(new { error = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            List<object> list = new List<object>();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                // We JOIN tbl_courses so we can show the Course Code in the UI
                string query = @"
                    SELECT m.MatrixID, m.CourseID, c.CourseCode, m.SchoolYear, 
                           m.TuitionPerUnit, m.RegFee, m.MiscFee, m.LabFee 
                    FROM tbl_fee_matrix m
                    INNER JOIN tbl_courses c ON m.CourseID = c.CourseID
                    ORDER BY m.SchoolYear DESC, c.CourseCode ASC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                MatrixID = reader["MatrixID"],
                                CourseID = reader["CourseID"],
                                CourseCode = reader["CourseCode"].ToString(),
                                SchoolYear = reader["SchoolYear"].ToString(),
                                TuitionPerUnit = reader["TuitionPerUnit"],
                                RegFee = reader["RegFee"],
                                MiscFee = reader["MiscFee"],
                                LabFee = reader["LabFee"]
                            });
                        }
                    }
                }
            }
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveFeeMatrix(int id, int courseId, string schoolYear, decimal tuition, decimal reg, decimal misc, decimal lab)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = id == 0
                        ? @"INSERT INTO tbl_fee_matrix (CourseID, SchoolYear, TuitionPerUnit, RegFee, MiscFee, LabFee) 
                            VALUES (@cId, @sy, @tuit, @reg, @misc, @lab)"
                        : @"UPDATE tbl_fee_matrix SET CourseID = @cId, SchoolYear = @sy, TuitionPerUnit = @tuit, 
                            RegFee = @reg, MiscFee = @misc, LabFee = @lab WHERE MatrixID = @id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@cId", courseId);
                        cmd.Parameters.AddWithValue("@sy", schoolYear);
                        cmd.Parameters.AddWithValue("@tuit", tuition);
                        cmd.Parameters.AddWithValue("@reg", reg);
                        cmd.Parameters.AddWithValue("@misc", misc);
                        cmd.Parameters.AddWithValue("@lab", lab);
                        if (id != 0) cmd.Parameters.AddWithValue("@id", id);

                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteFeeMatrix(int id)
        {
            if (IsNotAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "DELETE FROM tbl_fee_matrix WHERE MatrixID = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Cannot delete. It may be linked to student assessments." });
            }
        }
      

        [HttpGet]
        public JsonResult GetDashboardMetrics()
        {
            if (IsNotAdmin()) return Json(new { success = false });

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // 1. Get Total Students
                    int totalStudents = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM tbl_students", conn))
                        totalStudents = (int)cmd.ExecuteScalar();

                    // 2. Get Financial Totals
                    decimal totalAssessed = 0, totalPaid = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(NetTotal), 0) FROM tbl_assessments", conn))
                        totalAssessed = (decimal)cmd.ExecuteScalar();

                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM tbl_payments", conn))
                        totalPaid = (decimal)cmd.ExecuteScalar();

                    decimal totalOutstanding = totalAssessed - totalPaid;
                    decimal collectionRate = totalAssessed > 0 ? (totalPaid / totalAssessed) * 100 : 0;

                    // 3. Get Recent 5 Payments
                    var recentPayments = new List<object>();
                    string payQuery = @"
                        SELECT TOP 5 p.PaymentDate, s.FullName, p.Amount 
                        FROM tbl_payments p
                        INNER JOIN tbl_students s ON p.StudentID = s.StudentID
                        ORDER BY p.PaymentDate DESC";

                    using (SqlCommand cmd = new SqlCommand(payQuery, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            recentPayments.Add(new
                            {
                                Date = Convert.ToDateTime(r["PaymentDate"]).ToString("MMM dd, yyyy"),
                                Name = r["FullName"].ToString(),
                                Amount = Convert.ToDecimal(r["Amount"])
                            });
                        }
                    }

                    // 4. Get Population by Course
                    var popByCourse = new List<object>();
                    string popQuery = @"
                        SELECT c.CourseCode, COUNT(s.StudentID) AS StudentCount
                        FROM tbl_students s
                        INNER JOIN tbl_courses c ON s.CourseID = c.CourseID
                        GROUP BY c.CourseCode";

                    using (SqlCommand cmd = new SqlCommand(popQuery, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            popByCourse.Add(new
                            {
                                CourseCode = r["CourseCode"].ToString(),
                                Count = Convert.ToInt32(r["StudentCount"])
                            });
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        metrics = new
                        {
                            totalStudents,
                            totalAssessed,
                            totalPaid,
                            totalOutstanding,
                            collectionRate = Math.Round(collectionRate, 2)
                        },
                        recentPayments,
                        popByCourse
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}