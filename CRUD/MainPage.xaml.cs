using CRUD.Model;
using CRUD.Services;

namespace CRUD;

public partial class MainPage : ContentPage
{
	DatabaseService db;
	bool isUpdating = false;
	int updateId;

	public MainPage()
	{
		InitializeComponent();
		db = new DatabaseService();
		LoadClasses();
		LoadSubjects();
		LoadStudents();
	}

	// Load classes into list and picker
	private void LoadClasses()
	{
		var classes = db.GetClasses();
		classesList.ItemsSource = null;
		classesList.ItemsSource = classes;

		classPicker.ItemsSource = classes;
		classPicker.ItemDisplayBinding = new Binding("ClassName");
	}

	private void LoadSubjects()
	{
		var subjects = db.GetSubjects();
		subjectPicker.ItemsSource = subjects;
		subjectPicker.ItemDisplayBinding = new Binding("SubjectName");
	}

	private void LoadStudents()
	{
		studentsList.ItemsSource = null;
		studentsList.ItemsSource = db.GetStudents();
	}

	// Add new class
	private void AddClass_Clicked(object sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(classNameEntry.Text))
			return;

		db.AddClass(classNameEntry.Text);
		classNameEntry.Text = "";
		LoadClasses();
	}

	// Delete class
	private async void DeleteClass_Clicked(object sender, EventArgs e)
	{
		bool confirm = await DisplayAlert("Delete Class", "Are you sure you want to delete this class?", "Yes", "No");
		if (!confirm) return;

		Button button = sender as Button;
		SchoolClass schoolClass = button.CommandParameter as SchoolClass;

		db.DeleteClass(schoolClass.Id);
		LoadClasses();
	}

	private void AddStudent_Clicked(object sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(nameEntry.Text) ||
			subjectPicker.SelectedItem == null ||
			classPicker.SelectedItem == null)
			return;

		var selectedSubject = subjectPicker.SelectedItem as Subject;
		var selectedClass = classPicker.SelectedItem as SchoolClass;

		if (isUpdating)
		{
			db.UpdateStudent(updateId, nameEntry.Text, selectedSubject.Id, selectedClass.Id);
			isUpdating = false;
			addUpdateBtn.Text = "Add Student";
		}
		else
		{
			db.AddStudent(nameEntry.Text, selectedSubject.Id, selectedClass.Id);
		}

		nameEntry.Text = "";
		subjectPicker.SelectedItem = null;
		classPicker.SelectedItem = null;
		LoadStudents();
	}

	private void UpdateStudent_Clicked(object sender, EventArgs e)
	{
		Button button = sender as Button;
		Student student = button.CommandParameter as Student;

		nameEntry.Text = student.Name;

		// Select the subject in picker
		var subjects = db.GetSubjects();
		subjectPicker.ItemsSource = subjects;
		subjectPicker.ItemDisplayBinding = new Binding("SubjectName");
		subjectPicker.SelectedItem = subjects.FirstOrDefault(s => s.Id == student.SubjectId);

		// Select the class in picker
		var classes = db.GetClasses();
		classPicker.ItemsSource = classes;
		classPicker.ItemDisplayBinding = new Binding("ClassName");
		classPicker.SelectedItem = classes.FirstOrDefault(c => c.Id == student.ClassId);

		isUpdating = true;
		updateId = student.Id;
		addUpdateBtn.Text = "Save new Update";
	}

	private async void DeleteStudent_Clicked(object sender, EventArgs e)
	{
		bool confirm = await DisplayAlert("Delete Student", "Are you sure you want to delete this student?", "Yes", "No");
		if (!confirm) return;

		Button button = sender as Button;
		Student student = button.CommandParameter as Student;

		db.DeleteStudent(student.Id);
		LoadStudents();
	}

	private void SearchBar_TextChanged(object sender, TextChangedEventArgs e)
	{
		string keyword = e.NewTextValue.ToLower();

		List<Student> allStudents = db.GetStudents();

		studentsList.ItemsSource = allStudents
			.Where(s => s.Name.ToLower().Contains(keyword))
			.ToList();
	}
}