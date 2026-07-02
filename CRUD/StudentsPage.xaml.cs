using CRUD.Model;
using CRUD.Services;

namespace CRUD
{
	public partial class StudentsPage : ContentPage
	{
		DatabaseService db = new DatabaseService();
		int updatingId = -1;

		public StudentsPage()
		{
			InitializeComponent();
		}

		protected override void OnAppearing()
		{
			base.OnAppearing();
			LoadClasses();
			LoadSubjects();
			LoadStudents();
		}

		void LoadClasses()
		{
			var classes = db.GetClasses();
			classPicker.ItemsSource = classes;
			classPicker.ItemDisplayBinding = new Binding("ClassName");
		}

		void LoadSubjects()
		{
			var subjects = db.GetSubjects();
			subjectPicker.ItemsSource = subjects;
			subjectPicker.ItemDisplayBinding = new Binding("SubjectName");
		}

		void LoadStudents()
		{
			studentsList.ItemsSource = null;
			studentsList.ItemsSource = db.GetStudents();
		}

		void AddStudent_Clicked(object sender, EventArgs e)
		{
			var name = nameEntry.Text?.Trim();
			var selectedSubject = subjectPicker.SelectedItem as Subject;
			var selectedClass = classPicker.SelectedItem as SchoolClass;

			if (string.IsNullOrEmpty(name) ||
				selectedSubject == null ||
				selectedClass == null) return;

			if (updatingId == -1)
			{
				db.AddStudent(name, selectedSubject.Id, selectedClass.Id);
			}
			else
			{
				db.UpdateStudent(updatingId, name, selectedSubject.Id, selectedClass.Id);
				updatingId = -1;
				addUpdateBtn.Text = "Add Student";
				cancelBtn.IsVisible = false;
			}

			nameEntry.Text = "";
			subjectPicker.SelectedItem = null;
			classPicker.SelectedItem = null;
			LoadStudents();
		}

		void UpdateStudent_Clicked(object sender, EventArgs e)
		{
			var btn = sender as Button;
			var student = btn?.CommandParameter as Student;
			if (student == null) return;

			updatingId = student.Id;
			nameEntry.Text = student.Name;

			var subjects = subjectPicker.ItemsSource as List<Subject>;
			subjectPicker.SelectedItem = subjects?
				.FirstOrDefault(s => s.Id == student.SubjectId);

			var classes = classPicker.ItemsSource as List<SchoolClass>;
			classPicker.SelectedItem = classes?
				.FirstOrDefault(c => c.Id == student.ClassId);

			addUpdateBtn.Text = "Save Update";
			cancelBtn.IsVisible = true;
		}

		async void DeleteStudent_Clicked(object sender, EventArgs e)
		{
			bool confirm = await DisplayAlert("Delete Student", "Are you sure you want to delete this student?", "Yes", "No");
			if (!confirm) return;

			var btn = sender as Button;
			var student = btn?.CommandParameter as Student;
			if (student == null) return;
			db.DeleteStudent(student.Id);
			LoadStudents();
		}

		void Cancel_Clicked(object sender, EventArgs e)
		{
			updatingId = -1;
			nameEntry.Text = "";
			subjectPicker.SelectedItem = null;
			classPicker.SelectedItem = null;
			addUpdateBtn.Text = "Add Student";
			cancelBtn.IsVisible = false;
		}

		void SearchBar_TextChanged(object sender, TextChangedEventArgs e)
		{
			studentsList.ItemsSource = null;
			studentsList.ItemsSource = db.SearchStudents(e.NewTextValue);
		}
	}
}