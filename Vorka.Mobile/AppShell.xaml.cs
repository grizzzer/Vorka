using Vorka.Mobile.Views;

namespace Vorka.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute("taskdetail", typeof(TaskDetailPage));
        Routing.RegisterRoute("taskedit", typeof(TaskEditPage));
        Routing.RegisterRoute("createtask", typeof(CreateTaskPage));
        Routing.RegisterRoute("projectdetail", typeof(ProjectDetailPage));
        Routing.RegisterRoute("createproject", typeof(CreateProjectPage));
        Routing.RegisterRoute("company", typeof(CompanyPage));
        Routing.RegisterRoute("teams", typeof(TeamManagementPage));
        Routing.RegisterRoute("rewards", typeof(RewardPage));
        Routing.RegisterRoute("subscription", typeof(SubscriptionPage));
    }
}
