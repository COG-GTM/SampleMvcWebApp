#region licence
// The MIT License (MIT)
// 
// Filename: TagsAsyncController.cs
// Date Created: 2014/06/30
// 
// Copyright (c) 2014 Jon Smith (www.selectiveanalytics.com & www.thereformedprogrammer.net)
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
#endregion
using System.Threading.Tasks;
using DataLayer.DataClasses.Concrete;
using GenericServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SampleWebApp.Infrastructure;
using ServiceLayer.TagServices;

namespace SampleWebApp.Controllers
{
    /// <summary>
    /// This is an example of a Controller using GenericServices database commands directly to the data class (other that List, which needs a DTO)
    /// In this case we are using async commands
    /// </summary>
    public class TagsAsyncController : Controller
    {
        private readonly ICrudServicesAsync _service;

        public TagsAsyncController(ICrudServicesAsync service)
        {
            _service = service;
        }

        // GET: TagsAsync
        public async Task<IActionResult> Index()
        {
            return View(await _service.ReadManyNoTracked<TagListDto>().ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var tag = await _service.ReadSingleAsync<Tag>(id);
            return tag == null ? NotFound() : View(tag);
        }


        public async Task<IActionResult> Edit(int id)
        {
            var tag = await _service.ReadSingleAsync<Tag>(id);
            return tag == null ? NotFound() : View(tag);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("TagId,Name,Slug")] Tag tag)
        {
            if (!ModelState.IsValid)
                //model errors so return immediately
                return View(tag);

            await _service.UpdateAndSaveAsync(tag);
            if (_service.IsValid)
            {
                TempData["message"] = _service.Message;
                return RedirectToAction("Index");
            }

            //else errors, so copy the errors over to the ModelState and return to view
            _service.CopyErrorsToModelState(ModelState, tag);
            return View(tag);
        }

        public IActionResult Create()
        {
            return View(new Tag());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Slug")] Tag tag)
        {
            if (!ModelState.IsValid)
                //model errors so return immediately
                return View(tag);

            await _service.CreateAndSaveAsync(tag);
            if (_service.IsValid)
            {
                TempData["message"] = _service.Message;
                return RedirectToAction("Index");
            }

            //else errors, so copy the errors over to the ModelState and return to view
            _service.CopyErrorsToModelState(ModelState, tag);
            return View(tag);
        }

        public async Task<IActionResult> Delete(int id)
        {

            await _service.DeleteAndSaveAsync<Tag>(id);
            if (_service.IsValid)
                TempData["message"] = _service.Message;
            else
                //else errors, so send back an error message
                TempData["errorMessage"] = _service.ErrorsAsHtml();

            return RedirectToAction("Index");
        }

        //--------------------------------------------

        public IActionResult CodeView()
        {
            return View();
        }

    }
}
