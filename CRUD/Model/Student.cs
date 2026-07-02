namespace CRUD.Model
{
	public class Student
	{
		public int Id { get; set; }
		public string Name { get; set; }
		public int SubjectId { get; set; }
		public string SubjectName { get; set; }
		public int ClassId { get; set; }
		public string ClassName { get; set; }
	}
}