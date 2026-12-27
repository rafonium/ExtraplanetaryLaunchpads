namespace KodeUI;

public class VerticalLayout : Layout
{
	public override void CreateUI()
	{
		Vertical().ControlChildSize(width: true, height: true).ChildForceExpand(width: false, height: false);
	}
}
