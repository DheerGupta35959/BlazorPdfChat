using BlazorPdfChat.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorPdfChat.Components.Pages
{
    public partial class Home : ComponentBase
    {

        [Inject] private PdfService Pdfs { get; set; } = default!;
        [Inject] private RetrievalService Retriever { get; set; } = default!;
        private bool _ingesting;
        private List<string>? _pdfs;
        private string _uploadMessage = string.Empty;
        private bool _uploadSuccess = false;

        protected override void OnInitialized()
        {
            try
            {
                Console.WriteLine("Home component OnInitialized called");
                Console.WriteLine($"PdfService: {Pdfs != null}");
                Console.WriteLine($"RetrievalService: {Retriever != null}");

                _pdfs = Pdfs.ListPdfs().ToList();
                Console.WriteLine($"PDFs found: {_pdfs.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in OnInitialized: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        private async Task OnUpload(InputFileChangeEventArgs e)
        {
            Console.WriteLine("OnUpload method called!");

            try
            {
                _uploadMessage = string.Empty;
                _uploadSuccess = false;
                await InvokeAsync(StateHasChanged);

                var files = e.GetMultipleFiles();
                Console.WriteLine($"Files selected: {files.Count()}");

                if (!files.Any())
                {
                    _uploadMessage = "No files selected.";
                    _uploadSuccess = false;
                    await InvokeAsync(StateHasChanged);
                    return;
                }

                foreach (var file in e.GetMultipleFiles())
                {
                    Console.WriteLine($"Processing file: {file.Name}, Size: {file.Size} bytes");
                    using var stream = file.OpenReadStream(maxAllowedSize: 50 * 1024 * 1024); // 50MB limit
                    await Pdfs.SaveUploadedAsync(stream, file.Name);
                    Console.WriteLine($"File processed: {file.Name}");
                }

                // Refresh the PDF list after upload
                _pdfs = Pdfs.ListPdfs().ToList();
                Console.WriteLine($"PDFs after upload: {string.Join(", ", _pdfs)}");

                _uploadMessage = $"Successfully uploaded {files.Count()} PDF file(s).";
                _uploadSuccess = true;
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                _uploadMessage = $"Error uploading file: {ex.Message}";
                _uploadSuccess = false;
                await InvokeAsync(StateHasChanged);
                Console.WriteLine($"Error uploading file: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        private async Task IngestAll()
        {
            _ingesting = true;
            await InvokeAsync(StateHasChanged);

            try
            {
                foreach (var pdf in Pdfs.ListPdfs())
                {
                    var chunks = Pdfs.ExtractChunksAsync(pdf); // This returns IAsyncEnumerable
                    await Retriever.IngestPdfAsync(pdf, chunks); // Pass the IAsyncEnumerable directly
                }
            }
            catch (Exception ex)
            {
                // You might want to add error handling here
                Console.WriteLine($"Error ingesting PDFs: {ex.Message}");
            }
            finally
            {
                _ingesting = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }
}

