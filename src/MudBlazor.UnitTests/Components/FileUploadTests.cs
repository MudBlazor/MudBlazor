// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MudBlazor.Extensions;
using MudBlazor.UnitTests.Dummy;
using MudBlazor.UnitTests.Mocks;
using MudBlazor.UnitTests.TestComponents.FileUpload;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class FileUploadTests : BunitTest
    {
        /// <summary>
        /// Disabling the upload also protects the selected file against drag events and pending chip callbacks.
        /// </summary>
        [Test]
        public async Task DisabledUpload_IgnoresDragClickAndChipRemoval()
        {
            var file = new DummyBrowserFile("invoice.pdf", DateTimeOffset.UnixEpoch, 0, "application/pdf", []);
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(p => p
                .Add(x => x.DragAndDrop, true)
                .Add(x => x.Files, file));
            var chip = comp.FindComponent<MudChip<string>>().Instance;
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));

            await comp.Find(".mud-file-upload-dragarea").DragEnterAsync();
            await comp.Find(".mud-file-upload-dragarea").ClickAsync();
            await comp.InvokeAsync(() => chip.OnClose.InvokeAsync(chip));

            comp.Instance.GetState(x => x.Dragging).Should().BeFalse();
            comp.Instance.GetFilenames().Should().Equal(file.Name);
            Context.JSInterop.Invocations["mudFileUpload.openFilePicker"].Should().BeEmpty();
        }

        /// <summary>
        /// Removing a single file by instance requires the original reference, even when names match.
        /// </summary>
        [Test]
        public async Task RemoveFile_OnlyClearsTheSelectedInstance()
        {
            var file = new DummyBrowserFile("report.txt", DateTimeOffset.UnixEpoch, 0, "text/plain", []);
            var other = new DummyBrowserFile(file.Name, DateTimeOffset.UnixEpoch, 0, "text/plain", []);
            var changes = new List<IBrowserFile>();
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(p => p
                .Add(x => x.Files, file)
                .Add(x => x.FilesChanged, changes.Add));

            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync(other))).Should().BeFalse();
            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync(" "))).Should().BeFalse();
            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync((IBrowserFile)null!))).Should().BeFalse();
            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync("missing.txt"))).Should().BeFalse();
            changes.Should().BeEmpty();
            comp.Instance.GetState(x => x.Files).Should().BeSameAs(file);

            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync(file))).Should().BeTrue();
            (await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync(file))).Should().BeFalse();
            changes.Should().ContainSingle().Which.Should().BeNull();
            comp.Instance.GetFilenames().Should().BeEmpty();
        }

        /// <summary>
        /// A failed removal leaves the list intact and removing the last file clears the binding once.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public async Task RemoveFile_LastFileClearsBinding(bool byName)
        {
            var file = new DummyBrowserFile("report.txt", DateTimeOffset.UnixEpoch, 0, "text/plain", []);
            var other = new DummyBrowserFile("missing.txt", DateTimeOffset.UnixEpoch, 0, "text/plain", []);
            var changes = new List<IReadOnlyList<IBrowserFile>>();
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(p => p
                .Add(x => x.Files, new[] { file })
                .Add(x => x.FilesChanged, changes.Add));

            Task<bool> Remove(IBrowserFile item) => comp.InvokeAsync(() => byName
                ? comp.Instance.RemoveFileAsync(item.Name)
                : comp.Instance.RemoveFileAsync(item));

            (await Remove(other)).Should().BeFalse();
            changes.Should().BeEmpty();
            comp.Instance.GetFilenames().Should().Equal(file.Name);

            (await Remove(file)).Should().BeTrue();
            (await Remove(file)).Should().BeFalse();
            changes.Should().ContainSingle().Which.Should().BeNull();
            comp.Instance.GetFilenames().Should().BeEmpty();
        }

        /// <summary>
        /// Verifies that invalid T values are logged using the provided ILogger
        /// </summary>
        [Test]
        public void InvalidTLogWarning()
        {
            var provider = new MockLoggerProvider();
            var logger = provider.CreateLogger(GetType().FullName) as MockLogger;
            Context.Services.AddLogging(x => x.ClearProviders().AddProvider(provider)); //set up the logging provider
            var comp = Context.Render<MudFileUpload<MudTextField<string>>>();

            var entries = logger.GetEntries();
            entries.Count.Should().Be(1);
            entries[0].Level.Should().Be(LogLevel.Warning);
            entries[0].Message.Should().Be(string.Format("T must be of type {0} or {1}",
                typeof(IReadOnlyList<IBrowserFile>), typeof(IBrowserFile)));
        }

        /// <summary>
        /// Checks the FileUpload CSS classes
        /// </summary>
        [Test]
        public void FileUpload_CSS()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.Class, "outer-test")
                .Add(x => x.InputClass, "inner-test"));

            comp.Find(".mud-input-control.mud-file-upload.outer-test"); //find outer div

            var innerClasses = comp.Find("input").GetAttribute("class"); //find inner input
            innerClasses.Should().Be("inner-test");
        }

        /// <summary>
        /// Ensures the underlying input receives the multiple attribute
        /// </summary>
        [Test]
        public void FileUpload_Multiple()
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>();

            var input = comp.Find("input");
            input.HasAttribute("multiple").Should().BeTrue();
        }

        /// <summary>
        /// Ensures the underlying input receives the hidden attribute (default case)
        /// </summary>
        [Test]
        public void FileUpload_HiddenTest1()
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>();

            var input = comp.Find("input");
            input.HasAttribute("hidden").Should().BeTrue();
        }

        /// <summary>
        /// Ensures the underlying input does not receive the hidden attribute
        /// </summary>
        [Test]
        public void FileUpload_HiddenTest2()
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters =>
                parameters.Add(x => x.Hidden, false));

            var input = comp.Find("input");
            input.HasAttribute("hidden").Should().BeFalse();
        }

        /// <summary>
        /// Ensures the underlying input receives the accept attribute
        /// </summary>
        [Test]
        public void FileUpload_Accept()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.Accept, ".png, .jpg"));

            var input = comp.Find("input");
            input.GetAttribute("accept").Should().Be(".png, .jpg");
        }

        /// <summary>
        /// Verifies the button template renders
        /// </summary>
        [Test]
        public void FileUpload_ButtonTemplateContextTest_Renders()
        {
            var comp = Context.Render<FileUploadWithDragAndDropActivatorTest>();

            var openFilePickerButton = comp.Find("button#open-file-picker-button");
            openFilePickerButton.ToMarkup().Should().Contain("Open file picker");

            var clearButton = comp.Find("button#clear-button");
            clearButton.ToMarkup().Should().Contain("Clear");
        }

        /// <summary>
        /// Verifies the ClearAsync function clears the Files property
        /// </summary>
        [Test]
        public async Task FileUpload_ClearAsync_Should_Clear_Files()
        {
            var fileName = "cat.jpg";
            var defaultFile = new DummyBrowserFile(fileName, DateTimeOffset.Now, 0, "image/jpeg", []);
            var comp = Context.Render<FileUploadWithDragAndDropActivatorTest>(parameters =>
                parameters.Add(x => x.File, defaultFile));
            var fileUploadComp = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            var fileUploadInstance = fileUploadComp.Instance;

            fileUploadInstance.Files.Should().NotBeNull();
            fileUploadInstance.Files!.Name.Should().Be(fileName);

            await comp.Find("button#clear-button").ClickAsync();

            fileUploadInstance.Files.Should().BeNull();
        }

        /// <summary>
        /// Verifies the OpenFilePickerAsync method opens the file picker when the file picker button is clicked
        /// <remarks>
        /// Native HTML buttons trigger the onclick event when the space or enter keys are pressed.
        /// If users use something that does not render a native button, they will need to add the appropriate keyboard event handlers.
        /// </remarks>
        /// </summary>
        [Test]
        public async Task FileUpload_OpenFilePickerAsync_Should_OpenFilePicker_When_Clicked()
        {
            var comp = Context.Render<FileUploadWithDragAndDropActivatorTest>();

            await comp.Find("button#open-file-picker-button").ClickAsync();

            Context.JSInterop.Invocations.Should().ContainSingle(invocation => invocation.Identifier == "mudFileUpload.openFilePicker");
        }

        /// <summary>
        /// Tests the OnFilesChangedEvent
        /// </summary>
        [Test]
        public async Task FileUpload_OnFilesChanged()
        {
            var fileContent = InputFileContent.CreateFromText("Garderoben is a farmer!", "upload.txt");

            var comp = Context.Render<FileUploadOnFilesChangedTest>();

            var input = comp.FindComponent<InputFile>();
            input.UploadFiles(fileContent);

            comp.Instance.File.Name.Should().Be("upload.txt");
            var fileString = await comp.Instance.File.GetFileContents();

            fileString.Should().Be("Garderoben is a farmer!");
        }

        /// <summary>
        /// Tests the FileValueChanged event bound to a form
        /// </summary>
        [Test]
        public async Task FileUpload_FileValueChanged()
        {
            InputFileContent[] fileContent =
            [
                InputFileContent.CreateFromText("Garderoben is a farmer!", "upload.txt"),
                InputFileContent.CreateFromText("A Balrog, servant of Morgoth", "upload2.txt")
            ];

            var comp = Context.Render<FileUploadFormValidationTest>();

            var inputs = comp.FindComponents<InputFile>();
            inputs.Count.Should().Be(2);

            inputs[0].UploadFiles(fileContent[0]); //upload single file

            comp.Instance.Model.File.Should().NotBeNull();
            comp.Instance.Model.File.Name.Should().Be("upload.txt");
            var fileString = await comp.Instance.Model.File.GetFileContents();
            fileString.Should().Be("Garderoben is a farmer!");

            inputs[1].UploadFiles(fileContent); //upload both files

            comp.Instance.Model.Files.Count.Should().Be(2);
            comp.Instance.Model.Files[0].Name.Should().Be("upload.txt");
            comp.Instance.Model.Files[1].Name.Should().Be("upload2.txt");
            var fileString1 = await comp.Instance.Model.Files[0].GetFileContents();
            fileString1.Should().Be("Garderoben is a farmer!");
            var fileString2 = await comp.Instance.Model.Files[1].GetFileContents();
            fileString2.Should().Be("A Balrog, servant of Morgoth");
        }

        /// <summary>
        /// Tests the FileValueChanged event bound to a form with validation
        /// </summary>
        [Test]
        public async Task FileUpload_Validation()
        {
            InputFileContent[] fileContent =
            [
                InputFileContent.CreateFromText("Garderoben is a farmer!", "upload.txt"),
                InputFileContent.CreateFromText("A Balrog, servant of Morgoth", "upload2.txt")
            ];

            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; //<<< rework this!
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            var comp = Context.Render<FileUploadFormValidationTest>();

            var form = comp.Instance.Form;
            await comp.InvokeAsync(() => form.ValidateAsync());

            form.IsValid.Should().BeFalse(); //form is invalid to start

            var single = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            single.Instance.GetState(x => x.ErrorText).Should().Be("'File' must not be empty.");
            single.Markup.Should().Contain("'File' must not be empty.");

            var multiple = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>();
            multiple.Instance.GetState(x => x.ErrorText).Should().Be("'Files' must not be empty.");
            multiple.Markup.Should().Contain("'Files' must not be empty.");

            var singleInput = single.FindComponent<InputFile>();
            singleInput.UploadFiles(fileContent[0]); //upload first file

            await comp.InvokeAsync(() => form.ValidateAsync());

            single.Instance.GetState(x => x.ErrorText).Should().BeNull();
            single.Markup.Should().NotContain("'File' must not be empty.");

            form.IsValid.Should().BeFalse(); //form is still invalid

            var multipleInput = multiple.FindComponent<InputFile>();
            multipleInput.UploadFiles(fileContent); //upload second files

            await comp.InvokeAsync(() => form.ValidateAsync());

            single.Instance.GetState(x => x.ErrorText).Should().BeNull();
            single.Markup.Should().NotContain("'Files' must not be empty.");

            form.IsValid.Should().BeTrue(); //form is now valid
        }

        /// <summary>
        /// Tests that more than 10 files can be uploaded
        /// </summary>
        [Test]
        public void FileUpload_MaximumFileCount()
        {
            List<InputFileContent> files = [];
            for (var i = 0; i < 11; i++)
            {
                files.Add(InputFileContent.CreateFromText("Garderoben is a farmer!", $"upload{i}.txt"));
            }

            files.Count.Should().Be(11); //ensure there are 11 files

            var comp = Context.Render<FileUploadMultipleFilesTest>();

            var multiple = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>();
            var multipleInput = multiple.FindComponent<InputFile>();
            multipleInput.UploadFiles([.. files]); //upload second files

            comp.Instance.Files.Count.Should()
                .Be(11); //if no error occurs, we have successfully uploaded more than 10 files
        }

        /// <summary>
        /// Makes sure the file upload is disabled
        /// </summary>
        [Test]
        public async Task FileUploadDisabled()
        {
            var comp = Context.Render<FileUploadDisabledTest>();
            comp.FindComponent<MudFileUpload<IBrowserFile>>().Find("input").HasAttribute("disabled").Should().BeFalse();
            comp.FindComponent<MudFileUpload<IBrowserFile>>().Find("button").HasAttribute("disabled").Should().BeFalse();

            await comp.SetParametersAndRenderAsync(parameters =>
                parameters.Add(x => x.Disabled,
                    true)); //The input and child button should be disabled when file upload is disabled

            comp.FindComponent<MudFileUpload<IBrowserFile>>().Find("input").HasAttribute("disabled").Should().BeTrue();
            comp.FindComponent<MudFileUpload<IBrowserFile>>().Find("button").HasAttribute("disabled").Should()
                .BeTrue(); //we need to test for a button as the MudButton replaces disabled labels with buttons
        }

        /// <summary>
        /// Verifies files are appended correctly
        /// </summary>
        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void FileUploadAppendMultiple(bool appendMultiple)
        {
            var comp = Context.Render<FileUploadAppendMultipleTest>(p =>
                p.Add(x => x.AppendMultipleFiles, appendMultiple));

            var input = comp.FindComponent<InputFile>();
            input.UploadFiles(GenerateFile(), GenerateFile(), GenerateFile()); //upload first file
            comp.Instance.Files.Count.Should().Be(3);

            input.UploadFiles(GenerateFile());
            comp.Instance.Files.Count.Should().Be(appendMultiple ? 4 : 1);

            static InputFileContent GenerateFile()
            {
                return InputFileContent.CreateFromText("snakex64 is Canadian", $"{Guid.NewGuid()}.txt");
            }
        }

        /// <summary>
        /// Verifies that a selection over <c>MaximumFileCount</c> shows the error and keeps the earlier files only when appending (#14095).
        /// </summary>
        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void FileUpload_OverMaximumFileCount_ShouldKeepEarlierFilesWhenAppending(bool appendMultiple)
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.AppendMultipleFiles, appendMultiple)
                .Add(p => p.MaximumFileCount, 2));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("first.txt", 1), CreateDummyFile("second.txt", 1));
            comp.FindComponents<InputFile>()[1].UploadFiles(CreateDummyFile("a.txt", 1), CreateDummyFile("b.txt", 1), CreateDummyFile("c.txt", 1));

            comp.Instance.GetState(x => x.ErrorText).Should().Be("Selected 3 files, which exceeds the maximum of 2");
            if (appendMultiple)
            {
                comp.Instance.GetState(x => x.Files).Select(f => f.Name).Should().Equal("first.txt", "second.txt");
            }
            else
            {
                comp.Instance.GetState(x => x.Files).Should().BeNull();
            }
        }

        /// <summary>
        /// Verifies that each selection shows only its own errors, so a valid selection clears the errors of the one before.
        /// </summary>
        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void FileUpload_NewSelection_ShouldReplaceErrorsFromPreviousSelection(bool appendMultiple)
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.AppendMultipleFiles, appendMultiple)
                .Add(p => p.MaximumFileCount, 2)
                .Add(p => p.MaxFileSize, 100L));

            comp.FindComponents<InputFile>()[0].UploadFiles(CreateDummyFile("a.txt", 1), CreateDummyFile("b.txt", 1), CreateDummyFile("c.txt", 1));
            comp.Instance.ValidationErrors.Should().Equal("Selected 3 files, which exceeds the maximum of 2");

            comp.FindComponents<InputFile>()[1].UploadFiles(CreateDummyFile("large.txt", 150));
            comp.Instance.ValidationErrors.Should().Equal("File 'large.txt' exceeds the maximum allowed size of 100 bytes.");

            comp.FindComponents<InputFile>()[2].UploadFiles(CreateDummyFile("valid.txt", 50));
            comp.Instance.ValidationErrors.Should().BeEmpty();
            comp.Instance.GetState(x => x.Error).Should().BeFalse();
            comp.Instance.GetState(x => x.ErrorText).Should().BeNull();
            comp.Instance.GetState(x => x.Files).Select(f => f.Name).Should().Equal("valid.txt");
        }

        /// <summary>
        /// Optional FileUpload should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalFileUpload_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required FileUpload should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredFileUpload_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required FileUpload attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredFileUploadAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// FileUpload should generate new InputFile on file change.
        /// </summary>
        [Test]
        public async Task Generate_new_InputFile_on_file_change()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>();

            // only 1 input element should be present
            comp.FindAll("input").Should().HaveCount(1);

            // trigger an OnChange on the internal InputFile
            var defaultFile = new DummyBrowserFile("filename.jpg", DateTimeOffset.Now, 0, "image/jpeg", []);
            await comp.InvokeAsync(() => comp.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([defaultFile])));

            // 2 input elements should now be present
            // one should be visible
            comp.FindAll("input:not(.d-none)").Should().HaveCount(1);
            // and the other should no longer be visible
            comp.FindAll("input.d-none").Should().HaveCount(1);
        }

        /// <summary>
        /// FileUpload should trigger the FilesChanged and OnFilesChanged callbacks when appropriate.
        /// </summary>
        [Test]
        public async Task Should_trigger_file_change_callbacks_as_expected()
        {
            var comp = Context.Render<FileUploadChangeCountTests>();

            // first file change should trigger both callbacks
            var fileContent = new byte[5];
            // fill file content with random bytes
            new Random().NextBytes(fileContent);
            var firstFile = new DummyBrowserFile("filename.jpg", DateTimeOffset.Now, 0, "image/jpeg", fileContent);
            await comp.InvokeAsync(() => comp.FindComponents<InputFile>()[0].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([firstFile])));

            comp.Instance.FilesChangedCount.Should().Be(1);
            comp.Instance.OnFilesChangedCount.Should().Be(1);

            // since a new InputFile is generated with each upload, we can get the last InputFile in the render chain to emulate a new upload
            // so when a new file reference is uploaded, both file change callbacks should be triggered
            new Random().NextBytes(fileContent);
            var secondFile = new DummyBrowserFile("filename.jpg", DateTimeOffset.Now, 0, "image/jpeg", fileContent);
            await comp.InvokeAsync(() => comp.FindComponents<InputFile>()[^1].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([secondFile])));

            comp.Instance.FilesChangedCount.Should().Be(2);
            comp.Instance.OnFilesChangedCount.Should().Be(2);
        }

        /// <summary>
        /// Tests drag and drop functionality
        /// </summary>
        [Test]
        public async Task FileUpload_DragAndDrop_Test()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.DragAndDrop, true));

            // Verify drag area exists
            comp.Find(".mud-file-upload-dragarea").Should().NotBeNull();

            // Test drag enter
            await comp.Find(".mud-file-upload-dragarea").DragEnterAsync();
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().Contain("mud-border-primary");

            // Test drag leave
            await comp.Find("input").DragLeaveAsync();
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().NotContain("mud-border-primary");

            // Test drag end
            await comp.Find("input").DragEndAsync();
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().NotContain("mud-border-primary");
        }

        /// <summary>
        /// Ensures first-class drag callbacks are invoked together with internal drag state handling.
        /// </summary>
        [Test]
        public async Task FileUpload_DragAndDrop_Should_Invoke_FirstClass_Drag_Callbacks()
        {
            var dragEnterCalls = 0;
            var dragLeaveCalls = 0;
            var dropCalls = 0;
            var dragEndCalls = 0;

            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.DragAndDrop, true)
                .Add(x => x.OnDragEnter, EventCallback.Factory.Create<DragEventArgs>(this, (DragEventArgs _) => dragEnterCalls++))
                .Add(x => x.OnDragLeave, EventCallback.Factory.Create<DragEventArgs>(this, (DragEventArgs _) => dragLeaveCalls++))
                .Add(x => x.OnDrop, EventCallback.Factory.Create<DragEventArgs>(this, (DragEventArgs _) => dropCalls++))
                .Add(x => x.OnDragEnd, EventCallback.Factory.Create<DragEventArgs>(this, (DragEventArgs _) => dragEndCalls++)));

            await comp.Find(".mud-file-upload-dragarea").DragEnterAsync();
            dragEnterCalls.Should().Be(1);
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().Contain("mud-border-primary");

            await comp.Find("input").DragLeaveAsync();

            dragLeaveCalls.Should().Be(1);
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().NotContain("mud-border-primary");

            await comp.Find("input").DragEnterAsync();
            dragEnterCalls.Should().Be(2);
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().Contain("mud-border-primary");

            await comp.Find("input").DropAsync(new DragEventArgs());
            dropCalls.Should().Be(1);
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().NotContain("mud-border-primary");

            await comp.Find("input").DragEnterAsync();
            await comp.Find("input").DragEndAsync();
            dragEndCalls.Should().Be(1);
            comp.Find(".mud-file-upload-dragarea").ClassList.Should().NotContain("mud-border-primary");
        }

        /// <summary>
        /// Ensures the default drag-and-drop activator uses a semantic button.
        /// </summary>
        [Test]
        public void FileUpload_DragAndDrop_DefaultActivator_Should_Render_Button()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.DragAndDrop, true));

            var dragAreaButton = comp.Find("button.mud-file-upload-dragarea");
            dragAreaButton.GetAttribute("type").Should().Be("button");
        }

        /// <summary>
        /// Ensures clicking the default drag-and-drop activator opens the native file picker.
        /// </summary>
        [Test]
        public async Task FileUpload_DragAndDrop_DefaultActivator_Click_Should_OpenFilePicker()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.DragAndDrop, true));

            await comp.Find("button.mud-file-upload-dragarea").ClickAsync();

            Context.JSInterop.Invocations.Should().ContainSingle(invocation => invocation.Identifier == "mudFileUpload.openFilePicker");
        }

        /// <summary>
        /// Ensures the default drag-and-drop activator reflects disabled state.
        /// </summary>
        [Test]
        public void FileUpload_DragAndDrop_DefaultActivator_Should_Respect_Disabled_State()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.DragAndDrop, true)
                .Add(x => x.Disabled, true));

            var dragAreaButton = comp.Find("button.mud-file-upload-dragarea");
            dragAreaButton.HasAttribute("disabled").Should().BeTrue();
            dragAreaButton.ClassList.Should().NotContain("mud-file-upload-dragarea-clickable");
        }

        /// <summary>
        /// Tests RemoveFileAsync functionality for single file
        /// </summary>
        [Test]
        public async Task FileUpload_RemoveFileAsync_SingleFile_Test()
        {
            var fileName = "test.txt";
            var defaultFile = new DummyBrowserFile(fileName, DateTimeOffset.Now, 0, "text/plain", []);
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(x => x.Files, defaultFile));

            // Verify initial state
            comp.Instance.Files.Should().NotBeNull();
            comp.Instance.GetFilenames().Should().ContainSingle(x => x == fileName);

            // Remove file
            await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync(fileName));

            // Verify file was removed
            comp.Instance.GetState(x => x.Files).Should().BeNull();
            comp.Instance.GetFilenames().Should().BeEmpty();
        }

        /// <summary>
        /// Tests RemoveFileAsync functionality for multiple files
        /// </summary>
        [Test]
        public async Task FileUpload_RemoveFileAsync_MultipleFiles_Test()
        {
            var files = new List<IBrowserFile>
            {
                new DummyBrowserFile("test1.txt", DateTimeOffset.Now, 0, "text/plain", []),
                new DummyBrowserFile("test2.txt", DateTimeOffset.Now, 0, "text/plain", [])
            };

            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(x => x.Files, files));

            // Verify initial state
            comp.Instance.Files.Should().HaveCount(2);
            comp.Instance.GetFilenames().Should().HaveCount(2);

            // Remove one file
            await comp.InvokeAsync(() => comp.Instance.RemoveFileAsync("test1.txt"));

            // Verify file was removed
            comp.Instance.GetState(x => x.Files).Should().HaveCount(1);
            comp.Instance.GetFilenames().Should().ContainSingle(x => x == "test2.txt");
        }

        /// <summary>
        /// Tests SelectedTemplate rendering
        /// </summary>
        [Test]
        public async Task FileUpload_SelectedTemplate_Test()
        {
            // Arrange
            var files = new List<IBrowserFile>
            {
                new DummyBrowserFile("test1.txt", DateTimeOffset.Now, 0, "text/plain", []),
                new DummyBrowserFile("test2.txt", DateTimeOffset.Now, 0, "text/plain", [])
            };

            // Create the component with initial template
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(x => x.SelectedTemplate, context => builder =>
                {
                    builder.AddContent(0, $"Selected files: {context?.Count ?? 0}");
                }));

            // Initial state should show 0 files
            comp.Markup.Should().Contain("Selected files: 0");

            // Simulate file upload by triggering OnChange
            var inputFile = comp.FindComponent<InputFile>();
            await comp.InvokeAsync(() => inputFile.Instance.OnChange.InvokeAsync(
                new InputFileChangeEventArgs(files)));

            // Re-render and verify
            comp.Render();
            comp.Markup.Should().Contain("Selected files: 2");
        }

        /// <summary>
        /// Tests the SuppressOnChangeWhenInvalid behavior in the FileUpload component
        /// </summary>
        [Test]
        public async Task FileUpload_SuppressOnChangeWhenInvalidTest()
        {
            // Arrange
            var suppressOnChangeWhenInvalid = true;
            var files = new List<IBrowserFile>
            {
                new DummyBrowserFile("valid.txt", DateTimeOffset.Now, 1024, "text/plain", []),
                new DummyBrowserFile("invalid.txt", DateTimeOffset.Now, 10485761, "text/plain", [])
            };

            var comp = Context.Render<FileUploadFormValidationTest>(parameters => parameters
                .Add(p => p.SuppressOnChangeWhenInvalid, suppressOnChangeWhenInvalid));

            // Act 1: Upload a valid file
            await comp.InvokeAsync(() => comp.FindComponents<InputFile>()[0].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([files[0]])));

            // Assert: The valid file should trigger OnFilesChanged
            comp.Instance.Model.File.Should().NotBeNull();
            comp.Instance.Model.File.Name.Should().Be("valid.txt");
            comp.Instance.OnFilesChangedCount.Should().Be(1);

            // Act 2: Upload an invalid file
            await comp.InvokeAsync(() => comp.FindComponents<InputFile>()[0].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([files[1]])));

            // Assert: The invalid file should NOT trigger OnFilesChanged
            comp.Instance.Model.File.Should().NotBeNull();
            comp.Instance.Model.File.Name.Should().Be("invalid.txt");
            comp.Instance.OnFilesChangedCount.Should().Be(1);
        }

        [Test]
        [TestCase(typeof(IBrowserFile))]
        [TestCase(typeof(IReadOnlyList<IBrowserFile>))]
        [TestCase(null)]
        public void GetFilenames_ShouldNotThrow_ForDifferentTypes(Type type)
        {
            // Act & Assert
            Action action = type switch
            {
                not null when type == typeof(IBrowserFile) => () => Context.Render<MudFileUpload<IBrowserFile>>().Instance.GetFilenames(),
                not null when type == typeof(IReadOnlyList<IBrowserFile>) => () => Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance.GetFilenames(),
                _ => () => Context.Render<MudFileUpload<object>>().Instance.GetFilenames()
            };

            action.Should().NotThrow();
        }

        private static InputFileContent CreateDummyFile(string fileName, long size)
        {
            var content = new byte[size];
            var file = new DummyBrowserFile(fileName, DateTimeOffset.Now, size, "application/octet-stream", content);

            return InputFileContent.CreateFromBinary(file.Content, file.Name, null, file.ContentType);
        }

        [Test]
        public void MaxFileSize_SingleFile_WithinLimit()
        {
            var comp = Context.Render<FileUploadSingleFileTest>(parameters => parameters.Add(p => p.MaxFileSize, 100L));

            var file = CreateDummyFile("test.txt", 50);
            var input = comp.FindComponent<InputFile>();

            input.UploadFiles(file);

            comp.Instance.File.Should().NotBeNull();
            comp.Instance.File.Name.Should().Be("test.txt");
            comp.Instance.File.Size.Should().Be(50);
        }

        [Test]
        public void MaxFileSize_SingleFile_ExceedsLimit()
        {
            var comp = Context.Render<FileUploadSingleFileTest>(parameters => parameters.Add(p => p.MaxFileSize, 100L));

            var file = CreateDummyFile("test.txt", 150);
            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;

            input.UploadFiles(file);

            comp.Instance.File.Should().BeNull(); // File should be rejected
            fileUpload.GetState(x => x.Error).Should().BeTrue();
            fileUpload.GetState(x => x.ErrorText).Should().Be("File 'test.txt' exceeds the maximum allowed size of 100 bytes.");
        }

        [Test]
        public void MaxFileSize_SingleFile_NoLimit()
        {
            var comp = Context.Render<FileUploadSingleFileTest>(parameters => parameters.Add(p => p.MaxFileSize, null));

            var file = CreateDummyFile("test.txt", 200);
            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;

            input.UploadFiles(file);

            comp.Instance.File.Should().NotBeNull();
            comp.Instance.File.Name.Should().Be("test.txt");
            comp.Instance.File.Size.Should().Be(200);
            fileUpload.GetState(x => x.Error).Should().BeFalse();
            fileUpload.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        [Test]
        public void MaxFileSize_MultipleFiles_AllWithinLimit()
        {
            var comp = Context.Render<FileUploadMultipleFilesTest>(parameters => parameters.Add(p => p.MaxFileSize, 100L));

            var file1 = CreateDummyFile("test1.txt", 50);
            var file2 = CreateDummyFile("test2.txt", 70);

            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance;

            input.UploadFiles(file1, file2);

            comp.Instance.Files.Should().NotBeNull();
            comp.Instance.Files.Count.Should().Be(2);
            comp.Instance.Files[0].Name.Should().Be("test1.txt");
            comp.Instance.Files[1].Name.Should().Be("test2.txt");
            fileUpload.GetState(x => x.Error).Should().BeFalse();
            fileUpload.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        [Test]
        public void MaxFileSize_MultipleFiles_SomeExceedLimit()
        {
            var comp = Context.Render<FileUploadMultipleFilesTest>(parameters => parameters.Add(p => p.MaxFileSize, 100L));

            var file1 = CreateDummyFile("test1.txt", 50);
            var file2 = CreateDummyFile("test2.txt", 120);
            var file3 = CreateDummyFile("test3.txt", 70);

            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance;

            input.UploadFiles(file1, file2, file3);

            // Assertions after OnChangeAsync
            comp.Instance.Files.Should().NotBeNull();
            comp.Instance.Files.Count.Should().Be(2);
            comp.Instance.Files.Should().Contain(f => f.Name == "test1.txt");
            comp.Instance.Files.Should().Contain(f => f.Name == "test3.txt");
            fileUpload.GetState(x => x.Error).Should().BeTrue();
            fileUpload.GetState(x => x.ErrorText).Should().Be("File 'test2.txt' exceeds the maximum allowed size of 100 bytes.");
        }

        [Test]
        public void MaxFileSize_MultipleFiles_AllExceedLimit()
        {
            var comp = Context.Render<FileUploadMultipleFilesTest>(parameters => parameters.Add(p => p.MaxFileSize, 100L));

            var file1 = CreateDummyFile("test1.txt", 120);
            var file2 = CreateDummyFile("test2.txt", 150);

            var input = comp.FindComponent<InputFile>();

            input.UploadFiles(file1, file2);
            var fileUpload = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance;

            comp.Instance.Files.Should().NotBeNull(); // It will be an empty list
            comp.Instance.Files.Count.Should().Be(0);
            fileUpload.GetState(x => x.Error).Should().BeTrue();

            var validationErrors = fileUpload.ValidationErrors;
            validationErrors.Should().HaveCount(2);
            validationErrors.Should().Contain("File 'test1.txt' exceeds the maximum allowed size of 100 bytes.");
            validationErrors.Should().Contain("File 'test2.txt' exceeds the maximum allowed size of 100 bytes.");
        }

        [Test]
        public void MaxFileSize_MultipleFiles_NoLimit()
        {
            var comp = Context.Render<FileUploadMultipleFilesTest>(parameters => parameters.Add(p => p.MaxFileSize, null));

            var file1 = CreateDummyFile("test1.txt", 200);
            var file2 = CreateDummyFile("test2.txt", 300);

            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance;

            input.UploadFiles(file1, file2);

            comp.Instance.Files.Should().NotBeNull();
            comp.Instance.Files.Count.Should().Be(2);
            comp.Instance.Files[0].Name.Should().Be("test1.txt");
            comp.Instance.Files[1].Name.Should().Be("test2.txt");
            fileUpload.GetState(x => x.Error).Should().BeFalse();
            fileUpload.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        [Test]
        public async Task MaxFileSize_ClearValidationAfterError()
        {
            var comp = Context.Render<FileUploadMultipleFilesTest>(parameters => parameters.Add(p => p.MaxFileSize, 100));

            var file1 = CreateDummyFile("test1.txt", 200);
            var file2 = CreateDummyFile("test2.txt", 300);

            var input = comp.FindComponent<InputFile>();

            input.UploadFiles(file1, file2);

            // Assert initial error state
            comp.Instance.Files.Should().BeEmpty();

            var fileUpload = comp.FindComponent<MudFileUpload<IReadOnlyList<IBrowserFile>>>().Instance;

            fileUpload.GetState(x => x.Error).Should().BeTrue();
            fileUpload.GetState(x => x.ErrorText).Should().Be("File 'test1.txt' exceeds the maximum allowed size of 100 bytes.");

            await comp.InvokeAsync(fileUpload.ClearAsync);

            // Assert cleared state
            comp.Instance.Files.Should().BeNull();
            fileUpload.GetState(x => x.Error).Should().BeFalse(); // Errors should be cleared
            fileUpload.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            fileUpload.ValidationErrors.Should().BeEmpty(); // ValidationErrors related to MaxFileSize should be cleared
        }

        [Test]
        public async Task MaxFileSize_ResetValidationAfterError()
        {
            var comp = Context.Render<FileUploadSingleFileTest>(parameters => parameters.Add(p => p.MaxFileSize, 100));

            var file1 = CreateDummyFile("test1.txt", 200);

            var input = comp.FindComponent<InputFile>();
            var fileUpload = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;

            input.UploadFiles(file1);

            // Assert initial error state
            comp.Instance.File.Should().BeNull();
            fileUpload.GetState(x => x.Error).Should().BeTrue();
            fileUpload.GetState(x => x.ErrorText).Should().Be("File 'test1.txt' exceeds the maximum allowed size of 100 bytes.");

            await comp.InvokeAsync(fileUpload.ResetValidationAsync);

            // Assert cleared state
            comp.Instance.File.Should().BeNull();
            fileUpload.GetState(x => x.Error).Should().BeFalse(); // Errors should be cleared
            fileUpload.GetState(x => x.ErrorText).Should().BeNullOrEmpty(); // ErrorText should be cleared
            fileUpload.ValidationErrors.Should().BeEmpty(); // ValidationErrors related to MaxFileSize should be cleared
        }

        /// <summary>
        /// A caller-supplied aria-required should win over the computed value, and required should still follow the parameter.
        /// </summary>
        [Test]
        public void FileUpload_Should_LetUserAttributesOverrideAriaRequired()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "aria-required", "true" } }));

            var input = comp.Find("input[type=file]");
            input.GetAttribute("aria-required").Should().Be("true");
            input.HasAttribute("required").Should().BeFalse();
        }

        /// <summary>
        /// The generated per-input id stays component-owned so the file picker interop keeps working.
        /// </summary>
        [Test]
        public void FileUpload_Should_KeepGeneratedInputId()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "id", "caller-id" } }));

            comp.Find("input[type=file]").GetAttribute("id").Should().NotBe("caller-id");
        }

        /// <summary>
        /// An invalid file input links to its error text.
        /// </summary>
        [Test]
        public async Task FileUpload_ShouldLinkInputToErrorText()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.ErrorId, "upload-error")
                .Add(p => p.ErrorText, "File required"));

            comp.Find("input[type=\"file\"]").HasAttribute("aria-describedby").Should().BeFalse();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Error, true));

            var input = comp.Find("input[type=\"file\"]");
            // A file input has no ARIA role that supports aria-invalid, so it is only linked to the text.
            input.HasAttribute("aria-invalid").Should().BeFalse();
            input.GetAttribute("aria-describedby").Should().Be("upload-error");
            comp.Find("#upload-error").TextContent.Trim().Should().Be("File required");
        }

        /// <summary>
        /// Verifies that folder mode renders the <c>webkitdirectory</c> and <c>multiple</c> attributes.
        /// </summary>
        [Test]
        public void FileUpload_Folder_ShouldRenderDirectoryAttributes()
        {
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true));

            var input = comp.Find("input[type=file]");
            input.HasAttribute("webkitdirectory").Should().BeTrue();
            input.HasAttribute("multiple").Should().BeTrue();
        }

        /// <summary>
        /// Verifies that folder mode with a single-file <c>T</c> renders neither <c>webkitdirectory</c> nor <c>multiple</c>.
        /// </summary>
        [Test]
        public void FileUpload_FolderWithSingleFile_ShouldNotRenderDirectoryAttributes()
        {
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.Folder, true));

            var input = comp.Find("input[type=file]");
            input.HasAttribute("webkitdirectory").Should().BeFalse();
            input.HasAttribute("multiple").Should().BeFalse();
        }

        /// <summary>
        /// Verifies that folder mode reads paths from the input that raised the change and pairs them with the files in order.
        /// </summary>
        [Test]
        public void FileUpload_Folder_ShouldPairFilesWithPaths()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));
            var inputId = comp.Find("input[type=file]").Id;
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", inputId, 0)
                .SetResult(["Photos/readme.txt", "Photos/2025/readme.txt"]);

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("readme.txt", 1), CreateDummyFile("readme.txt", 2));

            folderFiles.Select(f => (f.File.Size, f.RelativePath)).Should().Equal((1L, "Photos/readme.txt"), (2L, "Photos/2025/readme.txt"));
            comp.Instance.GetState(x => x.Files).Should().Equal(folderFiles.Select(f => f.File));
        }

        /// <summary>
        /// Verifies that paths a single call can't return are read with further calls, in order.
        /// </summary>
        [Test]
        public void FileUpload_Folder_ShouldReadPathsInSeveralCalls()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));
            var inputId = comp.Find("input[type=file]").Id;
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", inputId, 0).SetResult(["Docs/a.txt", "Docs/b.txt"]);
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", inputId, 2).SetResult(["Docs/c.txt"]);

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1), CreateDummyFile("b.txt", 1), CreateDummyFile("c.txt", 1));

            folderFiles.Select(f => f.RelativePath).Should().Equal("Docs/a.txt", "Docs/b.txt", "Docs/c.txt");
        }

        /// <summary>
        /// Verifies that a second folder selection reads its paths from the new input.
        /// </summary>
        [Test]
        public void FileUpload_Folder_SecondSelection_ShouldReadPathsFromNewInput()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));
            var firstInputId = comp.Find("input[type=file]").Id;
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", firstInputId, 0).SetResult(["First/a.txt"]);
            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1));

            var secondInputId = comp.FindAll("input[type=file]")[1].Id;
            secondInputId.Should().NotBe(firstInputId);
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", secondInputId, 0).SetResult(["Second/b.txt"]);
            comp.FindComponents<InputFile>()[1].UploadFiles(CreateDummyFile("b.txt", 1));

            folderFiles.Should().ContainSingle().Which.RelativePath.Should().Be("Second/b.txt");
        }

        /// <summary>
        /// Verifies that the folder callback leaves out files over <c>MaxFileSize</c>.
        /// </summary>
        [Test]
        public void FileUpload_Folder_ShouldLeaveOutFilesOverMaxFileSize()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.MaxFileSize, 100L)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));
            var inputId = comp.Find("input[type=file]").Id;
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", inputId, 0).SetResult(["Docs/small.txt", "Docs/large.txt"]);

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("small.txt", 50), CreateDummyFile("large.txt", 120));

            folderFiles.Should().ContainSingle().Which.RelativePath.Should().Be("Docs/small.txt");
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
        }

        /// <summary>
        /// Verifies that <c>SuppressOnChangeWhenInvalid</c> also suppresses the folder callback when validation fails.
        /// </summary>
        [Test]
        public void FileUpload_Folder_SuppressOnChangeWhenInvalid_ShouldNotReportFiles()
        {
            var raised = false;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.MaxFileSize, 100L)
                .Add(p => p.SuppressOnChangeWhenInvalid, true)
                .Add(p => p.OnFolderFilesChanged, _ => raised = true));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("small.txt", 50), CreateDummyFile("large.txt", 120));

            raised.Should().BeFalse();
        }

        /// <summary>
        /// Verifies that a folder over <c>MaximumFileCount</c> reports an empty list without reading paths, and still moves on to a fresh input.
        /// </summary>
        [Test]
        public void FileUpload_Folder_OverMaximumFileCount_ShouldReportEmptyList()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.MaximumFileCount, 1)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1), CreateDummyFile("b.txt", 1));

            folderFiles.Should().NotBeNull().And.BeEmpty();
            Context.JSInterop.Invocations.Should().NotContain(i => i.Identifier == "mudFileUpload.getRelativePaths");
            comp.FindAll("input[type=file]").Should().HaveCount(2);
        }

        /// <summary>
        /// Verifies that with <c>AppendMultipleFiles</c>, the folder callback reports only the new files while <c>Files</c> keeps both selections.
        /// </summary>
        [Test]
        public void FileUpload_Folder_AppendMultipleFiles_ShouldReportOnlyNewFiles()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.AppendMultipleFiles, true)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1));
            comp.FindComponents<InputFile>()[1].UploadFiles(CreateDummyFile("b.txt", 1), CreateDummyFile("c.txt", 1));

            folderFiles.Select(f => f.File.Name).Should().Equal("b.txt", "c.txt");
            comp.Instance.GetState(x => x.Files).Select(f => f.Name).Should().Equal("a.txt", "b.txt", "c.txt");
        }

        /// <summary>
        /// Verifies that files are still reported, with empty paths, when the browser returns no paths.
        /// </summary>
        [Test]
        public void FileUpload_Folder_PathsUnavailable_ShouldReportEmptyPaths()
        {
            IReadOnlyList<MudFileWithFolderPath> folderFiles = null;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.OnFolderFilesChanged, files => folderFiles = files));
            var inputId = comp.Find("input[type=file]").Id;
            Context.JSInterop.Setup<string[]>("mudFileUpload.getRelativePaths", inputId, 0).SetResult([]);

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1));

            folderFiles.Should().ContainSingle().Which.RelativePath.Should().BeEmpty();
        }

        /// <summary>
        /// Verifies that folder mode with a single-file <c>T</c> neither reads paths nor raises the folder callback.
        /// </summary>
        [Test]
        public void FileUpload_FolderWithSingleFile_ShouldNotReportFiles()
        {
            var raised = false;
            var comp = Context.Render<MudFileUpload<IBrowserFile>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.OnFolderFilesChanged, _ => raised = true));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1));

            raised.Should().BeFalse();
            Context.JSInterop.Invocations.Should().NotContain(i => i.Identifier == "mudFileUpload.getRelativePaths");
            comp.Instance.GetState(x => x.Files).Name.Should().Be("a.txt");
        }

        /// <summary>
        /// Verifies that a disabled folder upload ignores selections and does not raise the folder callback.
        /// </summary>
        [Test]
        public void FileUpload_FolderDisabled_ShouldNotReportFiles()
        {
            var raised = false;
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Folder, true)
                .Add(p => p.Disabled, true)
                .Add(p => p.OnFolderFilesChanged, _ => raised = true));

            comp.FindComponent<InputFile>().UploadFiles(CreateDummyFile("a.txt", 1));

            raised.Should().BeFalse();
        }

        /// <summary>
        /// Verifies that closing a chip removes only that file, even when another file has the same name.
        /// </summary>
        [Test]
        public async Task FileUpload_ChipClose_ShouldRemoveOnlyThatFile()
        {
            var first = new DummyBrowserFile("readme.txt", DateTimeOffset.Now, 1, "text/plain", []);
            var second = new DummyBrowserFile("readme.txt", DateTimeOffset.Now, 2, "text/plain", []);
            var comp = Context.Render<MudFileUpload<IReadOnlyList<IBrowserFile>>>(parameters => parameters
                .Add(p => p.Files, new List<IBrowserFile> { first, second }));

            await comp.FindAll(".mud-chip-close-button")[0].ClickAsync();

            comp.Instance.GetState(x => x.Files).Should().Equal(second);
            comp.FindAll(".mud-chip").Should().ContainSingle();
        }
    }
}
