using CRUD.Model;
using CRUD.Services;

namespace CRUD
{
	public partial class ClassesPage : ContentPage
	{
		DatabaseService db = new DatabaseService();

		public ClassesPage()
		{
			InitializeComponent();
		}

		protected override void OnAppearing()
		{
			base.OnAppearing();
			LoadClasses();
		}

		void LoadClasses()
		{
			classesList.ItemsSource = null;
			classesList.ItemsSource = db.GetClasses();
		}

		void AddClass_Clicked(object sender, EventArgs e)
		{
			var name = classNameEntry.Text?.Trim();
			if (string.IsNullOrEmpty(name)) return;
			db.AddClass(name);
			classNameEntry.Text = "";
			LoadClasses();
		}

		void DeleteClass_Clicked(object sender, EventArgs e)
		{
			var btn = sender as Button;
			var cls = btn?.CommandParameter as SchoolClass;
			if (cls == null) return;
			db.DeleteClass(cls.Id);
			LoadClasses();
		}
	}
}