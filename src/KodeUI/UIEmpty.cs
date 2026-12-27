namespace KodeUI;

public class UIEmpty : Layout
{
	public override void CreateUI()
	{
	}

	public override void Style()
	{
	}

	protected override string GetStylePath(bool isParent = false)
	{
		if (isParent)
		{
			return GetParentStylePath();
		}
		return base.GetStylePath(isParent);
	}
}
