
using Xunit;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace ErikForwerk.TestAbstractions.v3.Models;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class TestFileCleanUp : IDisposable
{
	private readonly ITestOutputHelper? _output;
	private readonly string[] _filePaths;

	public TestFileCleanUp(ITestOutputHelper Output, params string[] FilePaths)
	{
		_output		= Output;
		_filePaths	= FilePaths;
	}

	public TestFileCleanUp(params string[] FilePaths)
	{
		_output		= null;
		_filePaths	= FilePaths;
	}

	public void Dispose()
	{
		foreach (string filePath in _filePaths)
		{
			if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
			{
				File.Delete(filePath);
				_output?.WriteLine($"Cleaned up test file: [{filePath}]");
			}
			else
			{
				_output?.WriteLine($"[WARNING] Clean-up test file: Invalid path or missing file [{filePath}]");
			}
		}
	}
}
