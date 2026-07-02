using CRUD.Model;
using CRUD.Services;

namespace CRUD
{
	public partial class SubjectsPage : ContentPage
	{
		DatabaseService db = new DatabaseService();

		public SubjectsPage()
		{
			InitializeComponent();
		}

		protected override void OnAppearing()
		{
			base.OnAppearing();
			LoadSubjects();
		}

		void LoadSubjects()
		{
			subjectsList.ItemsSource = null;
			subjectsList.ItemsSource = db.GetSubjects();
		}

		void AddSubject_Clicked(object sender, EventArgs e)
		{
			var name = subjectNameEntry.Text?.Trim();
			if (string.IsNullOrEmpty(name)) return;
			db.AddSubject(name);
			subjectNameEntry.Text = "";
			LoadSubjects();
		}

		async void DeleteSubject_Clicked(object sender, EventArgs e)
		{
			bool confirm = await DisplayAlert("Delete Subject", "Are you sure you want to delete this subject?", "Yes", "No");
			if (!confirm) return;

			var btn = sender as Button;
			var subject = btn?.CommandParameter as Subject;
			if (subject == null) return;
			db.DeleteSubject(subject.Id);
			LoadSubjects();
		}
	}
}
