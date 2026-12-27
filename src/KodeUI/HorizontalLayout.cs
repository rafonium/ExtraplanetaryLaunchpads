namespace KodeUI;

public class HorizontalLayout : Layout
{
	public override void CreateUI()
	{
		Horizontal().ControlChildSize(width: true, height: true).ChildForceExpand(width: false, height: false);
	}
}
