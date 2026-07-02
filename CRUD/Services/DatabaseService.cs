using CRUD.Model;
using Microsoft.Data.Sqlite;
using SQLitePCL;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CRUD.Services
{
	public class DatabaseService
	{
		SqliteConnection db;

		public DatabaseService()
		{
			string dbPath = Path.Combine(FileSystem.AppDataDirectory, "students6.db");
			db = new SqliteConnection($"Data Source={dbPath}");
			db.Open();

			// Enable foreign keys
			using (var cmd = db.CreateCommand())
			{
				cmd.CommandText = "PRAGMA foreign_keys = ON";
				cmd.ExecuteNonQuery();
			}

			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText =
					@"CREATE TABLE IF NOT EXISTS Subjects(
						Id INTEGER PRIMARY KEY AUTOINCREMENT,
						SubjectName TEXT
					)";
				cmd.ExecuteNonQuery();

				cmd.CommandText =
					@"CREATE TABLE IF NOT EXISTS Classes(
						Id INTEGER PRIMARY KEY AUTOINCREMENT,
						ClassName TEXT
					)";
				cmd.ExecuteNonQuery();

				// Check if Students table exists
				cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Students'";
				bool studentsTableExists = cmd.ExecuteScalar() != null;

				if (studentsTableExists)
				{
					// Check if old Students table exists with Subject column
					cmd.CommandText = "PRAGMA table_info(Students)";
					var hasSubjectColumn = false;
					var hasSubjectIdColumn = false;

					using (var reader = cmd.ExecuteReader())
					{
						while (reader.Read())
						{
							string columnName = reader.GetString(1);
							if (columnName == "Subject") hasSubjectColumn = true;
							if (columnName == "SubjectId") hasSubjectIdColumn = true;
						}
					}

					// If old schema exists, migrate to new schema
					if (hasSubjectColumn && !hasSubjectIdColumn)
					{
						MigrateOldSchema(cmd);
					}
					else if (hasSubjectIdColumn)
					{
						// Check if table has CASCADE deletes - if not, recreate it
						cmd.CommandText = @"SELECT sql FROM sqlite_master WHERE type='table' AND name='Students'";
						var tableSQL = cmd.ExecuteScalar() as string;
						if (tableSQL != null && !tableSQL.Contains("ON DELETE CASCADE"))
						{
							// Recreate table with CASCADE deletes
							RecreateStudentsTableWithCascade(cmd);
						}
					}
				}

				// Create Students table with new schema
				cmd.CommandText =
					@"CREATE TABLE IF NOT EXISTS Students(
						Id INTEGER PRIMARY KEY AUTOINCREMENT,
						Name TEXT,
						SubjectId INTEGER,
						ClassId INTEGER,
						FOREIGN KEY (SubjectId) REFERENCES Subjects(Id) ON DELETE CASCADE,
						FOREIGN KEY (ClassId) REFERENCES Classes(Id) ON DELETE CASCADE
					)";
				cmd.ExecuteNonQuery();
			}
		}

		private void RecreateStudentsTableWithCascade(SqliteCommand cmd)
		{
			try
			{
				// Create temporary table with new schema
				cmd.CommandText = @"CREATE TABLE Students_new(
					Id INTEGER PRIMARY KEY AUTOINCREMENT,
					Name TEXT,
					SubjectId INTEGER,
					ClassId INTEGER,
					FOREIGN KEY (SubjectId) REFERENCES Subjects(Id) ON DELETE CASCADE,
					FOREIGN KEY (ClassId) REFERENCES Classes(Id) ON DELETE CASCADE
				)";
				cmd.ExecuteNonQuery();

				// Copy existing data
				cmd.CommandText = @"INSERT INTO Students_new(Id, Name, SubjectId, ClassId)
					SELECT Id, Name, SubjectId, ClassId FROM Students";
				cmd.ExecuteNonQuery();

				// Drop old table and rename new one
				cmd.CommandText = "DROP TABLE Students";
				cmd.ExecuteNonQuery();

				cmd.CommandText = "ALTER TABLE Students_new RENAME TO Students";
				cmd.ExecuteNonQuery();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Error recreating Students table: {ex.Message}");
			}
		}

		private void MigrateOldSchema(SqliteCommand cmd)
		{
			// Create temporary table with new schema
			cmd.CommandText = @"CREATE TABLE Students_new(
				Id INTEGER PRIMARY KEY AUTOINCREMENT,
				Name TEXT,
				SubjectId INTEGER,
				ClassId INTEGER,
				FOREIGN KEY (SubjectId) REFERENCES Subjects(Id) ON DELETE CASCADE,
				FOREIGN KEY (ClassId) REFERENCES Classes(Id) ON DELETE CASCADE
			)";
			cmd.ExecuteNonQuery();

			// Copy data from old table to new table
			// Insert subjects from old Subject column into Subjects table
			cmd.CommandText = @"INSERT INTO Subjects(SubjectName) 
				SELECT DISTINCT Subject FROM Students WHERE Subject IS NOT NULL";
			cmd.ExecuteNonQuery();

			// Copy data with subject ID lookup
			cmd.CommandText = @"INSERT INTO Students_new(Id, Name, SubjectId, ClassId)
				SELECT s.Id, s.Name, 
					(SELECT Id FROM Subjects WHERE SubjectName = s.Subject),
					s.ClassId
				FROM Students s";
			cmd.ExecuteNonQuery();

			// Drop old table and rename new one
			cmd.CommandText = "DROP TABLE Students";
			cmd.ExecuteNonQuery();

			cmd.CommandText = "ALTER TABLE Students_new RENAME TO Students";
			cmd.ExecuteNonQuery();
		}


		public void AddClass(string className)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "INSERT INTO Classes(ClassName) VALUES(@ClassName)";
				cmd.Parameters.AddWithValue("@ClassName", className);
				cmd.ExecuteNonQuery();
			}
		}

		public void AddSubject(string subjectName)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "INSERT INTO Subjects(SubjectName) VALUES(@SubjectName)";
				cmd.Parameters.AddWithValue("@SubjectName", subjectName);
				cmd.ExecuteNonQuery();
			}
		}


		public List<SchoolClass> GetClasses()
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "SELECT Id, ClassName FROM Classes";

				using (SqliteDataReader reader = cmd.ExecuteReader())
				{
					List<SchoolClass> classes = new List<SchoolClass>();

					while (reader.Read())
					{
						classes.Add(new SchoolClass
						{
							Id = reader.GetInt32(0),
							ClassName = reader.GetString(1)
						});
					}

					return classes;
				}
			}
		}

		public List<Subject> GetSubjects()
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "SELECT Id, SubjectName FROM Subjects";

				using (SqliteDataReader reader = cmd.ExecuteReader())
				{
					List<Subject> subjects = new List<Subject>();

					while (reader.Read())
					{
						subjects.Add(new Subject
						{
							Id = reader.GetInt32(0),
							SubjectName = reader.GetString(1)
						});
					}

					return subjects;
				}
			}
		}
		public void AddStudent(string name, int subjectId, int classId)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "INSERT INTO Students(Name, SubjectId, ClassId) VALUES(@Name, @SubjectId, @ClassId)";
				cmd.Parameters.AddWithValue("@Name", name);
				cmd.Parameters.AddWithValue("@SubjectId", subjectId);
				cmd.Parameters.AddWithValue("@ClassId", classId);
				cmd.ExecuteNonQuery();
			}
		}

		public List<Student> GetStudents()
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = @"SELECT Students.Id, Students.Name, Students.SubjectId, 
								Subjects.SubjectName, Students.ClassId, Classes.ClassName 
								FROM Students 
								LEFT JOIN Subjects ON Students.SubjectId = Subjects.Id
								LEFT JOIN Classes ON Students.ClassId = Classes.Id";

				using (SqliteDataReader reader = cmd.ExecuteReader())
				{
					List<Student> students = new List<Student>();

					while (reader.Read())
					{
						students.Add(new Student
						{
							Id = reader.GetInt32(0),
							Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
							SubjectId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
							SubjectName = reader.IsDBNull(3) ? "" : reader.GetString(3),
							ClassId = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
							ClassName = reader.IsDBNull(5) ? "" : reader.GetString(5)
						});
					}

					return students;
				}
			}
		}

		public void UpdateStudent(int id, string name, int subjectId, int classId)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "UPDATE Students SET Name=@Name, SubjectId=@SubjectId, ClassId=@ClassId WHERE Id=@Id";
				cmd.Parameters.AddWithValue("@Name", name);
				cmd.Parameters.AddWithValue("@SubjectId", subjectId);
				cmd.Parameters.AddWithValue("@ClassId", classId);
				cmd.Parameters.AddWithValue("@Id", id);
				cmd.ExecuteNonQuery();
			}
		}

		public void DeleteStudent(int id)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "DELETE FROM Students WHERE Id=@Id";
				cmd.Parameters.AddWithValue("@Id", id);
				cmd.ExecuteNonQuery();
			}
		}

		public List<Student> SearchStudents(string keyword)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = @"SELECT Students.Id, Students.Name, Students.SubjectId,
								Subjects.SubjectName, Students.ClassId, Classes.ClassName
								FROM Students
								LEFT JOIN Subjects ON Students.SubjectId = Subjects.Id
								LEFT JOIN Classes ON Students.ClassId = Classes.Id
								WHERE Students.Name LIKE @keyword";
				cmd.Parameters.AddWithValue("@keyword", "%" + keyword + "%");

				using (SqliteDataReader reader = cmd.ExecuteReader())
				{
					List<Student> students = new List<Student>();

					while (reader.Read())
					{
						students.Add(new Student
						{
							Id = reader.GetInt32(0),
							Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
							SubjectId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
							SubjectName = reader.IsDBNull(3) ? "" : reader.GetString(3),
							ClassId = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
							ClassName = reader.IsDBNull(5) ? "" : reader.GetString(5)
						});
					}

					return students;
				}
			}
		}

		public void DeleteClass(int id)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "DELETE FROM Classes WHERE Id=@Id";
				cmd.Parameters.AddWithValue("@Id", id);
				cmd.ExecuteNonQuery();
			}
		}

		public void DeleteSubject(int id)
		{
			using (SqliteCommand cmd = db.CreateCommand())
			{
				cmd.CommandText = "DELETE FROM Subjects WHERE Id=@Id";
				cmd.Parameters.AddWithValue("@Id", id);
				cmd.ExecuteNonQuery();
			}
		}
	}
}