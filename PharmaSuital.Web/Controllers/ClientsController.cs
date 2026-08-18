using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 5. CLIENTS CONTROLLER - Client Management
    // ========================================================================
    [Authorize]
    public class ClientsController : Controller
    {
        private readonly IClientService _clientService;

        public ClientsController(IClientService clientService)
        {
            _clientService = clientService;
        }

        // GET: /Clients
        public async Task<IActionResult> Index(string searchTerm)
        {
            IEnumerable<Client> clients;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                clients = await _clientService.SearchClientsAsync(searchTerm);
                ViewBag.SearchTerm = searchTerm;
            }
            else
            {
                clients = await _clientService.GetAllClientsAsync();
            }

            return View(clients);
        }

        // GET: /Clients/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var purchaseHistory = await _clientService.GetClientPurchaseHistoryAsync(id);
            var totalSpending = await _clientService.GetClientTotalSpendingAsync(id);
            var referralCount = await _clientService.GetReferralCountAsync(id);

            ViewBag.PurchaseHistory = purchaseHistory;
            ViewBag.TotalSpending = totalSpending;
            ViewBag.ReferralCount = referralCount;

            return View(client);
        }

        // GET: /Clients/Create
        public async Task<IActionResult> Create()
        {
            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View();
        }

        // POST: /Clients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClientCreateEditViewModel model)
        {
            if (ModelState.IsValid)
            {
                var client = new Client
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Phone = model.Phone,
                    Address = model.Address,
                    DateOfBirth = model.DateOfBirth,
                    Gender = model.Gender,
                    ReferredByClientId = model.ReferredByClientId,
                    ReferredByName = model.ReferredByName,
                    ReferredByType = model.ReferredByType,
                    MedicalNotes = model.MedicalNotes,
                    Allergies = model.Allergies,
                    IsActive = model.IsActive
                };

                var result = await _clientService.CreateClientAsync(client);
                if (result)
                {
                    TempData["Success"] = "Client created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to create client.");
            }

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View(model);
        }

        // GET: /Clients/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var model = new ClientCreateEditViewModel
            {
                Id = client.Id,
                FirstName = client.FirstName,
                LastName = client.LastName,
                Email = client.Email,
                Phone = client.Phone,
                Address = client.Address,
                DateOfBirth = client.DateOfBirth,
                Gender = client.Gender,
                ReferredByClientId = client.ReferredByClientId,
                ReferredByName = client.ReferredByName,
                ReferredByType = client.ReferredByType,
                MedicalNotes = client.MedicalNotes,
                Allergies = client.Allergies,
                IsActive = client.IsActive
            };

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            ViewBag.CreatedAt = client.CreatedAt;
            ViewBag.UpdatedAt = client.UpdatedAt;
            return View(model);
        }

        // POST: /Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClientCreateEditViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Load the existing entity so CreatedAt and navigation collections are preserved —
                // only the fields exposed on the view model are ever overwritten.
                var client = await _clientService.GetClientByIdAsync(id);
                if (client == null)
                {
                    return NotFound();
                }

                client.FirstName = model.FirstName;
                client.LastName = model.LastName;
                client.Email = model.Email;
                client.Phone = model.Phone;
                client.Address = model.Address;
                client.DateOfBirth = model.DateOfBirth;
                client.Gender = model.Gender;
                client.ReferredByClientId = model.ReferredByClientId;
                client.ReferredByName = model.ReferredByName;
                client.ReferredByType = model.ReferredByType;
                client.MedicalNotes = model.MedicalNotes;
                client.Allergies = model.Allergies;
                client.IsActive = model.IsActive;

                var result = await _clientService.UpdateClientAsync(client);
                if (result)
                {
                    TempData["Success"] = "Client updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update client.");
            }

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View(model);
        }

        // POST: /Clients/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _clientService.DeleteClientAsync(id);
            if (result)
            {
                TempData["Success"] = "Client deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to delete client.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Clients/Referrals/5
        public async Task<IActionResult> Referrals(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var referrals = await _clientService.GetClientReferralsAsync(id);
            ViewBag.Client = client;
            return View(referrals);
        }
    }

}
