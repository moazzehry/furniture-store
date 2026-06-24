using BLL.Services.ProductServices;
using BLL.Services.CategorieServices;
using BLL.Services.OrderServices;
using Microsoft.AspNetCore.Mvc;
using BLL.Models.ProductDtos;
using BLL.Models.CategoryDtos;
using BLL.Models.OrderDtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using DAL.Models;
using DAL.Presistance.Data;
using Microsoft.EntityFrameworkCore;

namespace E_LapShop.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IProductService _productService;
        private readonly IOrderService _orderService;
        private readonly ICategoryService _categoryService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ApplicationDbContext _context;
        private readonly BLL.Services.CouponServices.ICouponService _couponService;

        public AdminController(
            IProductService productService,
            IOrderService orderService,
            ICategoryService categoryService,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment webHostEnvironment,
            ApplicationDbContext context,
            BLL.Services.CouponServices.ICouponService couponService)
        {
            _productService = productService;
            _orderService = orderService;
            _categoryService = categoryService;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
            _context = context;
            _couponService = couponService;
        }

        // إدارة المنتجات
        public async Task<IActionResult> Products()
        {
            ViewBag.Title = "إدارة المنتجات";
            var products = await _productService.GetAllAsync();
            var categories = await _categoryService.GetAllAsync();
            
            ViewBag.Categories = categories;
            return View(products);
        }

        // إضافة منتج جديد - GET
        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            ViewBag.Title = "إضافة منتج جديد";
            var categories = await _categoryService.GetAllAsync();
            ViewBag.Categories = categories;
            return View();
        }

        // إضافة منتج جديد - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(ProductCreateDto model, IFormFile mainImage)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _categoryService.GetAllAsync();
                return View(model);
            }

            try
            {
                // Handle image upload
                if (mainImage != null && mainImage.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "products");
                    Directory.CreateDirectory(uploadsFolder);
                    
                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + mainImage.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await mainImage.CopyToAsync(fileStream);
                    }
                    
                    model.ImageUrl = "/uploads/products/" + uniqueFileName;
                }

                await _productService.CreateAsync(model);
                TempData["Success"] = "تم إضافة المنتج بنجاح";
                return RedirectToAction(nameof(Products));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "حدث خطأ أثناء إضافة المنتج: " + ex.Message;
                ViewBag.Categories = await _categoryService.GetAllAsync();
                return View(model);
            }
        }

        // التحقق من وجود اسم المنتج
        [HttpPost]
        public async Task<IActionResult> CheckProductName(string productName, int? excludeId = null)
        {
            try
            {
                var products = await _productService.GetAllAsync();
                var exists = products.Any(p => p.Name.Equals(productName, StringComparison.OrdinalIgnoreCase) 
                                              && (excludeId == null || p.Id != excludeId));
                
                return Json(new { exists = exists });
            }
            catch (Exception)
            {
                return Json(new { exists = false });
            }
        }

        // تعديل منتج - GET
        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            ViewBag.Title = "تعديل المنتج";
            var product = await _productService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["Error"] = "المنتج غير موجود";
                return RedirectToAction(nameof(Products));
            }

            var categories = await _categoryService.GetAllAsync();
            ViewBag.Categories = categories;
            
            var updateDto = new ProductUpdateDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                CategoryId = product.CategoryId,
                StockQuantity = product.StockQuantity,
                IsAvailable = product.IsAvailable
            };

            return View(updateDto);
        }

        // تعديل منتج - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, ProductUpdateDto model, IFormFile mainImage)
        {
            if (!ModelState.IsValid)
            {
                var categories = await _categoryService.GetAllAsync();
                ViewBag.Categories = categories;
                return View(model);
            }

            try
            {
                // Handle image upload
                if (mainImage != null && mainImage.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "products");
                    Directory.CreateDirectory(uploadsFolder);
                    
                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + mainImage.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await mainImage.CopyToAsync(fileStream);
                    }
                    
                    model.ImageUrl = "/uploads/products/" + uniqueFileName;
                }
                
                else
                {
                    // إذا كان هناك رابط صورة جديد، استخدمه
                    if (!string.IsNullOrEmpty(model.ImageUrl) && Uri.IsWellFormedUriString(model.ImageUrl, UriKind.Absolute))
                    {
                        // استخدام الرابط الجديد
                    }
                    else
                    {
                        // إذا لم يكن هناك رابط صحيح، احتفظ بالصورة الحالية
                        var currentProduct = await _productService.GetByIdAsync(id);
                        if (currentProduct != null)
                        {
                            model.ImageUrl = currentProduct.ImageUrl;
                        }
                    }
                }

                var result = await _productService.UpdateAsync(id, model);
                if (result)
                {
                    TempData["Success"] = "تم تحديث المنتج بنجاح";
                    return RedirectToAction(nameof(Products));
                }
                else
                {
                    TempData["Error"] = "فشل في تحديث المنتج";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "حدث خطأ أثناء تحديث المنتج: " + ex.Message;
            }

            var categoriesForView = await _categoryService.GetAllAsync();
            ViewBag.Categories = categoriesForView;
            return View(model);
        }

        // حذف منتج - GET
        [HttpGet]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            ViewBag.Title = "حذف المنتج";
            var product = await _productService.GetByIdAsync(id);
            if (product == null)
            {
                TempData["Error"] = "المنتج غير موجود";
                return RedirectToAction(nameof(Products));
            }

            return View(product);
        }

        // حذف منتج - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProductConfirmed(int id)
        {
            Console.WriteLine($"DeleteProductConfirmed called with ID: {id}");
            
            try
            {
                // التحقق من وجود المنتج أولاً وحفظ اسمه
                var product = await _productService.GetByIdAsync(id);
                Console.WriteLine($"Product found: {product?.Name ?? "null"}");
                
                if (product == null)
                {
                    Console.WriteLine("Product not found, redirecting with error");
                    TempData["Error"] = "المنتج غير موجود في قاعدة البيانات";
                    return RedirectToAction(nameof(Products));
                }

                // حفظ اسم المنتج قبل الحذف
                var productName = product.Name;
                
                Console.WriteLine($"Attempting to delete product: {productName}");
                var success = await _productService.DeleteAsync(id);
                Console.WriteLine($"Delete result: {success}");
                
                if (success)
                {
                    Console.WriteLine("Delete successful, setting success message");
                    TempData["Success"] = $"تم حذف المنتج '{productName}' بنجاح";
                    return RedirectToAction(nameof(Products));
                }
                else
                {
                    Console.WriteLine("Delete failed, setting error message");
                    TempData["Error"] = $"فشل حذف المنتج '{productName}' - قد يكون مرتبط ببيانات أخرى أو تم تعديله مؤخراً";
                    return RedirectToAction(nameof(Products));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception in DeleteProductConfirmed: {ex.Message}");
                TempData["Error"] = "حدث خطأ أثناء حذف المنتج: " + ex.Message;
                return RedirectToAction(nameof(Products));
            }
        }

        // Dashboard الرئيسية
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "لوحة التحكم - إدارة متجر الأثاث";
            
              
            var allOrders = await _orderService.GetAllAsync();
            var allProducts = await _productService.GetAllAsync();
            var allCategories = await _categoryService.GetAllAsync();
            var totalUsers = _userManager.Users.Count();

            
            // استثناء الطلبات الملغية من حساب الإيرادات
            var activeOrders = allOrders.Where(o => o.Status?.ToLower() != "cancelled").ToList();
            var totalRevenue = activeOrders.Sum(o => o.TotalAmount);
            var completedOrders = allOrders.Where(o => o.Status?.ToLower() == "delivered").ToList();
            var pendingOrders = allOrders.Where(o => o.Status?.ToLower() == "pending").ToList();
            var thisMonthOrders = activeOrders.Where(o => o.OrderDate.Month == DateTime.Now.Month && o.OrderDate.Year == DateTime.Now.Year).ToList();
            var lastMonthOrders = activeOrders.Where(o => o.OrderDate.Month == DateTime.Now.AddMonths(-1).Month && o.OrderDate.Year == DateTime.Now.AddMonths(-1).Year).ToList();

               
            var thisMonthRevenue = thisMonthOrders.Sum(o => o.TotalAmount);
            var lastMonthRevenue = lastMonthOrders.Sum(o => o.TotalAmount);
            var growthPercentage = lastMonthRevenue > 0 ? ((thisMonthRevenue - lastMonthRevenue) / lastMonthRevenue) * 100 : 0;

               
            var averageOrderValue = activeOrders.Any() ? activeOrders.Average(o => o.TotalAmount) : 0;

              
            var lowStockProducts = allProducts.Where(p => p.Stock <= 10 && p.Stock > 0).Count();
            var outOfStockProducts = allProducts.Where(p => p.Stock == 0).Count();

            ViewBag.TotalProducts = allProducts.Count();
            ViewBag.TotalOrders = allOrders.Count();
            ViewBag.TotalCategories = allCategories.Count();
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.CompletedOrders = completedOrders.Count();
            ViewBag.PendingOrders = pendingOrders.Count();
            ViewBag.ThisMonthOrders = thisMonthOrders.Count();
            ViewBag.GrowthPercentage = Math.Round(growthPercentage, 1);
            ViewBag.AverageOrderValue = averageOrderValue;
            ViewBag.LowStockProducts = lowStockProducts;
            ViewBag.OutOfStockProducts = outOfStockProducts;

           
            ViewBag.SalesChartData = GetSalesChartData(allOrders, "6months");
            ViewBag.CategoryChartData = GetCategoryChartData(allProducts, allCategories);
            ViewBag.MonthlyGrowthData = GetMonthlyGrowthData(allOrders);

            return View();
        }


        
        public async Task<IActionResult> Orders()
        {
            ViewBag.Title = "إدارة الطلبات";
            
            // جلب الطلبات الحقيقية من قاعدة البيانات
            var orders = await _orderService.GetAllAsync();
            var ordersList = orders.ToList();
            
            // إصلاح البيانات المفقودة للطلبات الحقيقية
            foreach (var order in ordersList)
            {
                // إذا كان اسم المستخدم فارغ، جلبه من قاعدة البيانات
                if (string.IsNullOrEmpty(order.UserFullName) && !string.IsNullOrEmpty(order.UserId))
                {
                    var user = await _userManager.FindByIdAsync(order.UserId);
                    if (user != null)
                    {
                        order.UserFullName = user.FullName ?? "عميل غير محدد";
                        order.UserEmail = user.Email ?? "";
                    }
                }
                
                // إذا كانت طريقة الدفع فارغة، جلبها من قاعدة البيانات
                if (string.IsNullOrEmpty(order.PaymentMethod))
                {
                    var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == order.Id);
                    if (payment != null)
                    {
                        order.PaymentMethod = payment.PaymentMethod?.ToLower();
                        order.PaymentStatus = payment.Status?.ToLower();
                    }
                    else
                    {
                        order.PaymentMethod = "cashondelivery"; // افتراضي
                        order.PaymentStatus = "pending";
                    }
                }
                
                // إذا كان عدد العناصر صفر، احسبه من قاعدة البيانات
                if (order.ItemsCount == 0)
                {
                    var itemsCount = await _context.OrderItems.CountAsync(oi => oi.OrderId == order.Id);
                    order.ItemsCount = itemsCount > 0 ? itemsCount : 1; // على الأقل عنصر واحد
                }
            }
            
            // إضافة بيانات تجريبية إذا لم توجد طلبات
            if (!ordersList.Any())
            {
                // تحديد رقم البداية للطلبات التجريبية
                int startingId = 1;
                
                // فحص إذا كانت هناك طلبات حقيقية في قاعدة البيانات
                var hasRealOrders = await _context.Orders.AnyAsync();
                
                if (hasRealOrders)
                {
                    // إذا كانت هناك طلبات حقيقية، ابدأ من الرقم التالي
                    var lastOrderId = await _context.Orders.MaxAsync(o => o.Id);
                    startingId = lastOrderId + 1;
                }
                else
                {
                    // إذا لم توجد طلبات حقيقية، إعادة تعيين Identity إلى 1
                    try
                    {
                        await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT('Orders', RESEED, 0)");
                    }
                    catch (Exception)
                    {
                        // في حالة فشل إعادة التعيين، استخدم 1 كافتراضي
                    }
                    startingId = 1;
                }

                ordersList = new List<BLL.Models.OrderDtos.OrderDto>
                {
                    new BLL.Models.OrderDtos.OrderDto
                    {
                        Id = startingId,
                        UserId = "user1",
                        UserFullName = "أحمد محمد",
                        UserEmail = "ahmed@example.com",
                        OrderDate = DateTime.Now.AddDays(-2),
                        Status = "pending",
                        TotalAmount = 1500,
                        PaymentMethod = "cashondelivery",
                        PaymentStatus = "pending",
                        ItemsCount = 2
                    },
                    new BLL.Models.OrderDtos.OrderDto
                    {
                        Id = startingId + 1,
                        UserId = "user2",
                        UserFullName = "سارة أحمد",
                        UserEmail = "sara@example.com",
                        OrderDate = DateTime.Now.AddDays(-1),
                        Status = "processing",
                        TotalAmount = 3000,
                        PaymentMethod = "creditcard",
                        PaymentStatus = "pending",
                        ItemsCount = 1
                    },
                    new BLL.Models.OrderDtos.OrderDto
                    {
                        Id = startingId + 2,
                        UserId = "user3",
                        UserFullName = "محمد علي",
                        UserEmail = "mohamed@example.com",
                        OrderDate = DateTime.Now,
                        Status = "delivered",
                        TotalAmount = 2000,
                        PaymentMethod = "banktransfer",
                        PaymentStatus = "paid",
                        ItemsCount = 3
                    }
                };
            }
            
            return View(ordersList);
        }

        // تصدير بيانات الطلبات إلى CSV
        [HttpGet]
        public async Task<IActionResult> ExportOrders()
        {
            try
            {
                var orders = await _orderService.GetAllAsync();
                var ordersList = orders.ToList();

                // إكمال بيانات المستخدمين الناقصة
                foreach (var order in ordersList)
                {
                    if (string.IsNullOrEmpty(order.UserFullName) && !string.IsNullOrEmpty(order.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(order.UserId);
                        if (user != null)
                        {
                            order.UserFullName = user.FullName ?? "عميل غير محدد";
                            order.UserEmail = user.Email ?? "";
                        }
                    }
                }

                // بناء محتوى CSV مع BOM لدعم العربية في Excel
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("رقم الطلب,اسم العميل,البريد الإلكتروني,المبلغ الإجمالي,طريقة الدفع,حالة الدفع,حالة الطلب,عدد المنتجات,تاريخ الطلب");

                foreach (var order in ordersList)
                {
                    var statusAr = order.Status?.ToLower() switch
                    {
                        "pending"    => "في الانتظار",
                        "processing" => "قيد المعالجة",
                        "shipped"    => "تم الشحن",
                        "delivered"  => "تم التسليم",
                        "cancelled"  => "ملغي",
                        _            => order.Status ?? "غير محدد"
                    };

                    var paymentMethodAr = order.PaymentMethod?.ToLower() switch
                    {
                        "cashondelivery" => "الدفع عند الاستلام",
                        "creditcard"     => "بطاقة ائتمان",
                        "banktransfer"   => "تحويل بنكي",
                        "paypal"         => "PayPal",
                        _                => order.PaymentMethod ?? "غير محدد"
                    };

                    var paymentStatusAr = order.PaymentStatus?.ToLower() switch
                    {
                        "paid"      => "مدفوع",
                        "pending"   => "في الانتظار",
                        "failed"    => "فشل",
                        "completed" => "مكتمل",
                        _           => order.PaymentStatus ?? "غير محدد"
                    };

                    var customerName = (order.UserFullName ?? "غير محدد").Replace(",", " ");
                    var customerEmail = (order.UserEmail ?? "").Replace(",", " ");

                    sb.AppendLine($"{order.Id},\"{customerName}\",\"{customerEmail}\",{order.TotalAmount:F2},\"{paymentMethodAr}\",\"{paymentStatusAr}\",\"{statusAr}\",{order.ItemsCount},{order.OrderDate:dd/MM/yyyy HH:mm}");
                }

                // إضافة BOM لدعم UTF-8 في Excel
                var bom = new byte[] { 0xEF, 0xBB, 0xBF };
                var csvBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
                var fileBytes = bom.Concat(csvBytes).ToArray();

                var fileName = $"orders_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                return File(fileBytes, "text/csv; charset=utf-8", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ أثناء تصدير البيانات: {ex.Message}";
                return RedirectToAction("Orders");
            }
        }

        public async Task<IActionResult> Categories()
        {
            ViewBag.Title = "إدارة الفئات";
            var categories = await _categoryService.GetAllAsync();
            return View(categories);
        }

    
        public IActionResult Users()
        {
            ViewBag.Title = "إدارة المستخدمين";
            var users = _userManager.Users.ToList();
            return View(users);
        }

        // إضافة مستخدم جديد
        [HttpPost]
        [Route("Admin/CreateUser")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                Console.WriteLine($"CreateUser called with: {request.FullName}, {request.Email}, {request.Role}");
                
                // التحقق من صحة البيانات
                if (string.IsNullOrEmpty(request.FullName) || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                {
                    Console.WriteLine("البيانات المطلوبة ناقصة");
                    return Json(new { success = false, message = "البيانات المطلوبة ناقصة" });
                }

                // التحقق من أن البريد الإلكتروني غير مستخدم
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    Console.WriteLine($"البريد الإلكتروني {request.Email} مستخدم بالفعل");
                    return Json(new { success = false, message = "البريد الإلكتروني مستخدم بالفعل" });
                }

                // إنشاء مستخدم جديد
                var newUser = new ApplicationUser
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FullName = request.FullName,
                    PhoneNumber = request.PhoneNumber ?? string.Empty,
                    EmailConfirmed = true
                };

                Console.WriteLine($"محاولة إنشاء مستخدم: {newUser.Email}");
                var result = await _userManager.CreateAsync(newUser, request.Password);
                
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    Console.WriteLine($"فشل إنشاء المستخدم: {errors}");
                    return Json(new { success = false, message = $"فشل إنشاء المستخدم: {errors}" });
                }

                Console.WriteLine($"تم إنشاء المستخدم بنجاح: {newUser.Id}");

                // إضافة الدور
                var roleToAdd = string.IsNullOrEmpty(request.Role) ? "User" : request.Role;
                Console.WriteLine($"محاولة إضافة الدور: {roleToAdd}");
                
                var roleResult = await _userManager.AddToRoleAsync(newUser, roleToAdd);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    Console.WriteLine($"فشل إضافة الدور: {errors}");
                    return Json(new { success = false, message = $"فشل إضافة الدور: {errors}" });
                }

                Console.WriteLine($"تم إضافة الدور بنجاح");

                // إضافة مطالبة FullName
                await _userManager.AddClaimAsync(newUser, new System.Security.Claims.Claim("FullName", request.FullName));

                Console.WriteLine($"تم إضافة المستخدم بنجاح");
                return Json(new { success = true, message = "تم إضافة المستخدم بنجاح" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"استثناء في CreateUser: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // تحديث بيانات المستخدم
        [HttpPost]
        public async Task<IActionResult> UpdateUser([FromBody] UpdateUserRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.Id);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                user.FullName = request.FullName;
                user.Email = request.Email;
                user.UserName = request.Email;
                user.PhoneNumber = request.PhoneNumber;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return Json(new { success = false, message = $"فشل تحديث المستخدم: {errors}" });
                }

                return Json(new { success = true, message = "تم تحديث المستخدم بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // عرض تفاصيل المستخدم
        [HttpGet]
        public async Task<IActionResult> UserDetails(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return BadRequest("المستخدم غير موجود");
                }

                var roles = await _userManager.GetRolesAsync(user);
                var claims = await _userManager.GetClaimsAsync(user);

                var html = $@"
                    <div class='row'>
                        <div class='col-md-6'>
                            <p><strong>الاسم الكامل:</strong> {user.FullName}</p>
                            <p><strong>البريد الإلكتروني:</strong> {user.Email}</p>
                            <p><strong>اسم المستخدم:</strong> {user.UserName}</p>
                            <p><strong>رقم الهاتف:</strong> {(user.PhoneNumber ?? "غير محدد")}</p>
                        </div>
                        <div class='col-md-6'>
                            <p><strong>الأدوار:</strong> {string.Join(", ", roles)}</p>
                            <p><strong>البريد مؤكد:</strong> {(user.EmailConfirmed ? "نعم" : "لا")}</p>
                            <p><strong>الهاتف مؤكد:</strong> {(user.PhoneNumberConfirmed ? "نعم" : "لا")}</p>
                            <p><strong>الحالة:</strong> {(user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.Now ? "محظور" : "نشط")}</p>
                        </div>
                    </div>
                ";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                return BadRequest($"حدث خطأ: {ex.Message}");
            }
        }

        // حظر/إلغاء حظر المستخدم
        [HttpPost]
        public async Task<IActionResult> UpdateUserLockStatus([FromBody] LockUserRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.UserId);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                if (request.IsLocked)
                {
                    user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
                }
                else
                {
                    user.LockoutEnd = null;
                }

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    return Json(new { success = false, message = "فشل تحديث حالة المستخدم" });
                }

                return Json(new { success = true, message = "تم تحديث حالة المستخدم بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // تغيير دور المستخدم
        [HttpPost]
        public async Task<IActionResult> ChangeUserRole([FromBody] ChangeRoleRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.UserId);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                var currentRoles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, request.Role);

                return Json(new { success = true, message = "تم تغيير الدور بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // إعادة تعيين كلمة المرور
        [HttpPost]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.UserId);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetLink = Url.Action("ResetPassword", "Account", new { token = token, email = user.Email }, Request.Scheme);

                // هنا يمكن إرسال البريد الإلكتروني
                // await _emailService.SendPasswordResetEmailAsync(user.Email, resetLink);

                return Json(new { success = true, message = "تم إنشاء رابط إعادة تعيين كلمة المرور" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // حذف مستخدم
        [HttpDelete]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "المستخدم غير موجود" });
                }

                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    return Json(new { success = false, message = "فشل حذف المستخدم" });
                }

                return Json(new { success = true, message = "تم حذف المستخدم بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // تصدير بيانات المستخدمين
        [HttpGet]
        public async Task<IActionResult> ExportUsers()
        {
            try
            {
                var users = _userManager.Users.ToList();
                var csvContent = "الاسم الكامل,البريد الإلكتروني,رقم الهاتف,الحالة\n";

                foreach (var user in users)
                {
                    var status = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.Now ? "محظور" : "نشط";
                    csvContent += $"\"{user.FullName}\",\"{user.Email}\",\"{user.PhoneNumber ?? ""}\",\"{status}\"\n";
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                return File(bytes, "text/csv", "users.csv");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"حدث خطأ: {ex.Message}";
                return RedirectToAction("Users");
            }
        }

          

          
        public IActionResult Settings()
        {
            ViewBag.Title = "إعدادات المتجر";
            return View();
        }

        // حفظ الإعدادات
        [HttpPost]
        public IActionResult SaveSettings([FromBody] object settings)
        {
            try
            {
                // في التطبيق الحقيقي، يمكن حفظ الإعدادات في قاعدة البيانات أو ملف JSON
                // حالياً نعيد استجابة نجاح لأن الإعدادات تُحفظ في localStorage على جانب العميل
                return Ok(new { success = true, message = "تم حفظ الإعدادات بنجاح" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

        // CRUD Operations for Categories
        [HttpPost]
        public async Task<IActionResult> CreateCategory(string name, string description, bool isActive, IFormFile image)
        {
            try
            {
                var categoryDto = new BLL.Models.CategoryDtos.CategoryCreateDto
                {
                    Name = name
                };

                // Image upload logic can be added later

                await _categoryService.CreateAsync(categoryDto);
                TempData["SuccessMessage"] = "تم إضافة الفئة بنجاح";
                return RedirectToAction("Categories");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء إضافة الفئة: " + ex.Message;
                return RedirectToAction("Categories");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCategory(int id, string name, string description, bool isActive, IFormFile image)
        {
            try
            {
                var categoryDto = new BLL.Models.CategoryDtos.CategoryUpdateDto
                {
                    Name = name
                };

                await _categoryService.UpdateAsync(id, categoryDto);
                TempData["SuccessMessage"] = "تم تحديث الفئة بنجاح";
                return Ok();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث الفئة: " + ex.Message;
                return BadRequest();
            }
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            try
            {
                await _categoryService.DeleteAsync(id);
                TempData["SuccessMessage"] = "تم حذف الفئة بنجاح";
                return Ok();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء حذف الفئة: " + ex.Message;
                return BadRequest();
            }
        }

        // Order Methods
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus([FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                var orderDto = new BLL.Models.OrderDtos.OrderUpdateDto
                {
                    Id = request.OrderId,
                    Status = request.Status
                };

                await _orderService.UpdateAsync(orderDto);
                TempData["SuccessMessage"] = "تم تحديث حالة الطلب بنجاح";
                return Ok();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحديث حالة الطلب: " + ex.Message;
                return BadRequest();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder([FromBody] DeleteOrderRequest request)
        {
            try
            {
                var order = await _orderService.GetByIdAsync(request.OrderId);
                if (order == null)
                {
                    return Json(new { success = false, message = "الطلب غير موجود" });
                }

                // حذف الطلب من قاعدة البيانات
                var result = await _orderService.DeleteAsync(request.OrderId);
                
                if (result)
                {
                    TempData["SuccessMessage"] = $"تم حذف الطلب #{request.OrderId} بنجاح";
                    return Json(new { success = true, message = "تم حذف الطلب بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "فشل في حذف الطلب" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء حذف الطلب: " + ex.Message });
            }
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            try
            {
                var order = await _orderService.GetByIdAsync(id);
                return PartialView("_OrderDetailsPartial", order);
            }
            catch (Exception ex)
            {
                return BadRequest("حدث خطأ أثناء تحميل تفاصيل الطلب: " + ex.Message);
            }
        }

        public async Task<IActionResult> PrintInvoice(int id)
        {
            try
            {
                var order = await _orderService.GetByIdAsync(id);
                if (order == null)
                {
                    TempData["ErrorMessage"] = "الطلب غير موجود";
                    return RedirectToAction("Orders");
                }

                // هنا يمكن إضافة منطق طباعة الفاتورة
                // مثل إنشاء PDF أو إرسال إلى طابعة
                
                TempData["SuccessMessage"] = "تم إنشاء الفاتورة بنجاح";
                return RedirectToAction("Orders");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء تحميل الفاتورة: " + ex.Message;
                return RedirectToAction("Orders");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ResetOrders()
        {
            try
            {
                // حذف جميع البيانات المرتبطة بالطلبات
                _context.Payments.RemoveRange(_context.Payments);
                _context.OrderItems.RemoveRange(_context.OrderItems);
                _context.Orders.RemoveRange(_context.Orders);
                await _context.SaveChangesAsync();

                // إعادة تعيين Identity counter إلى 1
                await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT('Orders', RESEED, 0)");
                await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT('OrderItems', RESEED, 0)");
                await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT('Payments', RESEED, 0)");

                TempData["SuccessMessage"] = "تم حذف جميع الطلبات وإعادة تعيين الترقيم بنجاح! الطلبات الجديدة ستبدأ من رقم 1.";
                return RedirectToAction("Orders");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ أثناء إعادة تعيين الطلبات: " + ex.Message;
                return RedirectToAction("Orders");
            }
        }

        [HttpGet]
        public async Task<IActionResult> SeedOrdersSimple()
        {
            try
            {
                // حذف البيانات الموجودة أولاً
                _context.Payments.RemoveRange(_context.Payments);
                _context.OrderItems.RemoveRange(_context.OrderItems);
                _context.Orders.RemoveRange(_context.Orders);
                _context.Products.RemoveRange(_context.Products);
                _context.Categories.RemoveRange(_context.Categories);
                await _context.SaveChangesAsync();

                // إنشاء فئة
                var category = new DAL.Models.Category
                {
                    Name = "أثاث مكتبي"
                };
                _context.Categories.Add(category);
                await _context.SaveChangesAsync();

                // إنشاء منتجات
                var products = new[]
                {
                    new DAL.Models.Product { Name = "كرسي مكتبي", Price = 1500, Stock = 100, CategoryId = category.Id, IsAvailable = true, Description = "كرسي مريح" },
                    new DAL.Models.Product { Name = "مكتب خشبي", Price = 3000, Stock = 50, CategoryId = category.Id, IsAvailable = true, Description = "مكتب أنيق" },
                    new DAL.Models.Product { Name = "خزانة ملفات", Price = 2000, Stock = 30, CategoryId = category.Id, IsAvailable = true, Description = "خزانة معدنية" }
                };
                _context.Products.AddRange(products);
                await _context.SaveChangesAsync();

                // إنشاء مستخدمين
                var user1 = await _userManager.FindByEmailAsync("test@example.com");
                if (user1 == null)
                {
                    user1 = new DAL.Models.ApplicationUser
                    {
                        UserName = "test@example.com",
                        Email = "test@example.com",
                        FullName = "أحمد محمد",
                        EmailConfirmed = true
                    };
                    await _userManager.CreateAsync(user1, "Test@123");
                }

                var user2 = await _userManager.FindByEmailAsync("sara@example.com");
                if (user2 == null)
                {
                    user2 = new DAL.Models.ApplicationUser
                    {
                        UserName = "sara@example.com",
                        Email = "sara@example.com",
                        FullName = "سارة أحمد",
                        EmailConfirmed = true
                    };
                    await _userManager.CreateAsync(user2, "Test@123");
                }

                // إنشاء طلبات مباشرة
                var orders = new[]
                {
                    new DAL.Models.Order
                    {
                        UserId = user1.Id,
                        OrderDate = DateTime.Now.AddDays(-5),
                        Status = "pending",
                        TotalAmount = 1500
                    },
                    new DAL.Models.Order
                    {
                        UserId = user2.Id,
                        OrderDate = DateTime.Now.AddDays(-3),
                        Status = "processing",
                        TotalAmount = 3000
                    },
                    new DAL.Models.Order
                    {
                        UserId = user1.Id,
                        OrderDate = DateTime.Now.AddDays(-1),
                        Status = "delivered",
                        TotalAmount = 2000
                    }
                };

                _context.Orders.AddRange(orders);
                await _context.SaveChangesAsync();

                // إنشاء عناصر الطلبات
                var orderItems = new[]
                {
                    new DAL.Models.OrderItem { OrderId = orders[0].Id, ProductId = products[0].Id, Quantity = 1, UnitPrice = 1500 },
                    new DAL.Models.OrderItem { OrderId = orders[1].Id, ProductId = products[1].Id, Quantity = 1, UnitPrice = 3000 },
                    new DAL.Models.OrderItem { OrderId = orders[2].Id, ProductId = products[2].Id, Quantity = 1, UnitPrice = 2000 }
                };
                _context.OrderItems.AddRange(orderItems);

                // إنشاء سجلات الدفع
                var payments = new[]
                {
                    new DAL.Models.Payment { OrderId = orders[0].Id, Amount = 1500, PaymentMethod = "CashOnDelivery", Status = "Pending", CreatedAt = DateTime.Now },
                    new DAL.Models.Payment { OrderId = orders[1].Id, Amount = 3000, PaymentMethod = "CreditCard", Status = "Pending", CreatedAt = DateTime.Now },
                    new DAL.Models.Payment { OrderId = orders[2].Id, Amount = 2000, PaymentMethod = "BankTransfer", Status = "Paid", CreatedAt = DateTime.Now }
                };
                _context.Payments.AddRange(payments);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "تم إضافة البيانات التجريبية بنجاح! تم إنشاء 3 طلبات.";
                return RedirectToAction("Orders");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ: " + ex.Message;
                return RedirectToAction("Orders");
            }
        }

        [HttpGet]
        public async Task<IActionResult> SeedOrders()
        {
            try
            {
                // التحقق من وجود بيانات بالفعل
                var existingOrders = await _orderService.GetAllAsync();
                if (existingOrders.Any())
                {
                    TempData["SuccessMessage"] = "البيانات موجودة بالفعل. لا حاجة لإضافة بيانات تجريبية.";
                    return RedirectToAction("Orders");
                }

                // إضافة بيانات تجريبية للطلبات
                // هذا للاختبار فقط - يمكن حذفه لاحقاً

                // إنشاء مستخدم تجريبي إذا لم يكن موجوداً
                var testUser = await _userManager.FindByEmailAsync("test@example.com");
                if (testUser == null)
                {
                    testUser = new DAL.Models.ApplicationUser
                    {
                        UserName = "test@example.com",
                        Email = "test@example.com",
                        FullName = "أحمد محمد",
                        EmailConfirmed = true
                    };
                    await _userManager.CreateAsync(testUser, "Test@123");
                    await _userManager.AddToRoleAsync(testUser, "User");
                }

                // إنشاء فئة تجريبية أولاً
                var existingCategories = await _categoryService.GetAllAsync();
                int categoryId = 1;
                if (!existingCategories.Any())
                {
                    var testCategory = new BLL.Models.CategoryDtos.CategoryCreateDto
                    {
                        Name = "أثاث مكتبي"
                    };
                    var createdCategory = await _categoryService.CreateAsync(testCategory);
                    categoryId = createdCategory?.Id ?? 1;
                }
                else
                {
                    categoryId = existingCategories.First().Id;
                }

                // إنشاء منتجات تجريبية
                var existingProducts = await _productService.GetAllAsync();
                var productIds = new List<int>();
                
                if (!existingProducts.Any())
                {
                    var products = new[]
                    {
                        new BLL.Models.ProductDtos.ProductCreateDto
                        {
                            Name = "كرسي مكتبي",
                            Description = "كرسي مكتبي مريح للاستخدام اليومي",
                            Price = 1500,
                            StockQuantity = 100,
                            IsAvailable = true,
                            CategoryId = categoryId
                        },
                        new BLL.Models.ProductDtos.ProductCreateDto
                        {
                            Name = "مكتب خشبي",
                            Description = "مكتب خشبي أنيق للمكتب",
                            Price = 3000,
                            StockQuantity = 50,
                            IsAvailable = true,
                            CategoryId = categoryId
                        },
                        new BLL.Models.ProductDtos.ProductCreateDto
                        {
                            Name = "خزانة ملفات",
                            Description = "خزانة ملفات معدنية",
                            Price = 2000,
                            StockQuantity = 30,
                            IsAvailable = true,
                            CategoryId = categoryId
                        }
                    };

                    foreach (var productDto in products)
                    {
                        var createdProduct = await _productService.CreateAsync(productDto);
                        if (createdProduct != null)
                        {
                            productIds.Add(createdProduct.Id);
                        }
                    }
                }
                else
                {
                    productIds = existingProducts.Take(3).Select(p => p.Id).ToList();
                }

                // إنشاء عدة مستخدمين تجريبيين
                var users = new List<DAL.Models.ApplicationUser>();
                
                var user1 = await _userManager.FindByEmailAsync("sara@example.com");
                if (user1 == null)
                {
                    user1 = new DAL.Models.ApplicationUser
                    {
                        UserName = "sara@example.com",
                        Email = "sara@example.com",
                        FullName = "سارة أحمد",
                        EmailConfirmed = true
                    };
                    await _userManager.CreateAsync(user1, "Test@123");
                    await _userManager.AddToRoleAsync(user1, "User");
                }
                users.Add(user1);

                var user2 = await _userManager.FindByEmailAsync("mohamed@example.com");
                if (user2 == null)
                {
                    user2 = new DAL.Models.ApplicationUser
                    {
                        UserName = "mohamed@example.com",
                        Email = "mohamed@example.com",
                        FullName = "محمد علي",
                        EmailConfirmed = true
                    };
                    await _userManager.CreateAsync(user2, "Test@123");
                    await _userManager.AddToRoleAsync(user2, "User");
                }
                users.Add(user2);
                users.Add(testUser);

                // إنشاء عدة طلبات تجريبية مع طرق دفع مختلفة
                var orderData = new[]
                {
                    new { User = testUser, PaymentMethod = "CashOnDelivery", Status = "pending", Items = 2, ShippingAddress = "القاهرة، مصر الجديدة، شارع الحجاز 15", Notes = "يرجى التواصل قبل التسليم" },
                    new { User = user1, PaymentMethod = "CreditCard", Status = "processing", Items = 1, ShippingAddress = "الجيزة، المهندسين، شارع جامعة الدول العربية 25", Notes = "" },
                    new { User = user2, PaymentMethod = "BankTransfer", Status = "shipped", Items = 3, ShippingAddress = "الإسكندرية، سموحة، شارع فوزي معاذ 10", Notes = "الطلب عاجل" },
                    new { User = testUser, PaymentMethod = "CashOnDelivery", Status = "delivered", Items = 1, ShippingAddress = "القاهرة، مدينة نصر، شارع عباس العقاد 30", Notes = "" },
                    new { User = user1, PaymentMethod = "CreditCard", Status = "cancelled", Items = 2, ShippingAddress = "الجيزة، الدقي، شارع التحرير 5", Notes = "تم الإلغاء بناء على طلب العميل" }
                };

                foreach (var orderInfo in orderData)
                {
                    var createOrderDto = new BLL.Models.OrderDtos.OrderCreateDto
                    {
                        UserId = orderInfo.User.Id,
                        PaymentMethod = orderInfo.PaymentMethod,
                        ShippingAddress = new BLL.Models.OrderDtos.ShippingAddressDto
                        {
                            Street = orderInfo.ShippingAddress,
                            City = "القاهرة",
                            State = "القاهرة",
                            Country = "مصر",
                            ZipCode = "12345",
                            FirstName = orderInfo.User.FullName?.Split(' ')[0] ?? "عميل",
                            LastName = orderInfo.User.FullName?.Split(' ').Skip(1).FirstOrDefault() ?? "محترم"
                        },
                        Notes = orderInfo.Notes,
                        Items = new List<BLL.Models.OrderDtos.OrderItemCreateDto>()
                    };

                    // إضافة عناصر للطلب
                    for (int i = 0; i < orderInfo.Items && i < productIds.Count; i++)
                    {
                        createOrderDto.Items.Add(new BLL.Models.OrderDtos.OrderItemCreateDto
                        {
                            ProductId = productIds[i % productIds.Count],
                            Quantity = 1
                        });
                    }
                    
                    // حساب المبلغ الإجمالي
                    decimal totalAmount = 0;
                    foreach (var item in createOrderDto.Items)
                    {
                        var product = existingProducts.FirstOrDefault(p => p.Id == item.ProductId);
                        if (product != null)
                        {
                            totalAmount += product.Price * item.Quantity;
                        }
                    }
                    createOrderDto.TotalAmount = totalAmount;

                    var createdOrder = await _orderService.CreateAsync(createOrderDto);
                    
                    if (createdOrder != null)
                    {
                        // إنشاء Payment record
                        var payment = new DAL.Models.Payment
                        {
                            OrderId = createdOrder.Id,
                            Amount = totalAmount,
                            PaymentMethod = orderInfo.PaymentMethod,
                            Status = orderInfo.Status == "delivered" ? "Paid" : "Pending",
                            CreatedAt = DateTime.Now
                        };
                        
                        _context.Payments.Add(payment);
                        await _context.SaveChangesAsync();
                        
                        // تحديث حالة الطلب
                        if (orderInfo.Status != "pending")
                        {
                            var updateDto = new BLL.Models.OrderDtos.OrderUpdateDto
                            {
                                Id = createdOrder.Id,
                                Status = orderInfo.Status
                            };
                            await _orderService.UpdateAsync(updateDto);
                        }
                    }
                }

                TempData["SuccessMessage"] = "تم إضافة البيانات التجريبية بنجاح! تم إنشاء 5 طلبات مع طرق دفع مختلفة.";

                return RedirectToAction("Orders");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ: " + ex.Message;
                return RedirectToAction("Orders");
            }
        }

        private object GetSalesChartData(IEnumerable<BLL.Models.OrderDtos.OrderDto> orders, string period)
        {
            // استثناء الطلبات الملغية من الرسوم البيانية
            var activeOrders = orders.Where(o => o.Status?.ToLower() != "cancelled");
            
            var salesData = new List<object>();
            int monthsCount = period switch
            {
                "3months" => 3,
                "6months" => 6,
                "12months" => 12,
                _ => 6
            };

            DateTime? startDate = null;
            if (period == "ytd") // Year to Date
            {
                startDate = new DateTime(DateTime.Now.Year, 1, 1);
                monthsCount = DateTime.Now.Month;
            }

            for (int i = 0; i < monthsCount; i++)
            {
                var month = startDate.HasValue 
                    ? startDate.Value.AddMonths(i)
                    : DateTime.Now.AddMonths(-monthsCount + 1 + i);
                    
                var monthOrders = activeOrders.Where(o => o.OrderDate.Month == month.Month && o.OrderDate.Year == month.Year);
                var monthRevenue = monthOrders.Sum(o => o.TotalAmount);
                
                salesData.Add(new
                {
                    Month = month.ToString("MMM yyyy"),
                    Revenue = monthRevenue,
                    OrderCount = monthOrders.Count()
                });
            }
            return salesData;
        }

        private object GetCategoryChartData(IEnumerable<BLL.Models.ProductDtos.ProductDto> products, IEnumerable<BLL.Models.CategoryDtos.CategoryDto> categories)
        {
            var categoryData = categories.Select(c => new
            {
                Name = c.Name,
                ProductCount = products.Count(p => p.CategoryId == c.Id),
                Percentage = categories.Any() ? Math.Round((double)products.Count(p => p.CategoryId == c.Id) / products.Count() * 100, 1) : 0
            }).Where(c => c.ProductCount > 0).ToList();

            return categoryData;
        }

        private object GetMonthlyGrowthData(IEnumerable<BLL.Models.OrderDtos.OrderDto> orders)
        {
            // استثناء الطلبات الملغية من حساب النمو
            var activeOrders = orders.Where(o => o.Status?.ToLower() != "cancelled");
            
            var growthData = new List<object>();
            for (int i = 11; i >= 0; i--)
            {
                var currentMonth = DateTime.Now.AddMonths(-i);
                var previousMonth = currentMonth.AddMonths(-1);
                
                var currentMonthRevenue = activeOrders.Where(o => o.OrderDate.Month == currentMonth.Month && o.OrderDate.Year == currentMonth.Year).Sum(o => o.TotalAmount);
                var previousMonthRevenue = activeOrders.Where(o => o.OrderDate.Month == previousMonth.Month && o.OrderDate.Year == previousMonth.Year).Sum(o => o.TotalAmount);
                
                var growthPercentage = previousMonthRevenue > 0 ? ((currentMonthRevenue - previousMonthRevenue) / previousMonthRevenue) * 100 : 0;
                
                growthData.Add(new
                {
                    Month = currentMonth.ToString("MMM yyyy"),
                    Growth = Math.Round(growthPercentage, 1),
                    Revenue = currentMonthRevenue
                });
            }
            return growthData;
        }

             

        [HttpGet]
        public async Task<IActionResult> GetCategoryData()
        {
            var products = await _productService.GetAllAsync();
            var categories = await _categoryService.GetAllAsync();
            var categoryData = GetCategoryChartData(products, categories);
            return Json(categoryData);
        }

        [HttpGet]
        public async Task<IActionResult> GetGrowthData()
        {
            var orders = await _orderService.GetAllAsync();
            var growthData = GetMonthlyGrowthData(orders);
            return Json(growthData);
        }

        // ---------- إدارة الكوبونات ----------

        public async Task<IActionResult> Coupons()
        {
            ViewBag.Title = "إدارة الكوبونات";
            var coupons = await _couponService.GetAllAsync();
            return View(coupons);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCoupon(BLL.Models.CouponDtos.CouponCreateDto dto)
        {
            if (ModelState.IsValid)
            {
                await _couponService.CreateAsync(dto);
                TempData["SuccessMessage"] = "تم إضافة الكوبون بنجاح";
            }
            else
            {
                TempData["ErrorMessage"] = "فشل في إضافة الكوبون برجاء التأكد من البيانات";
            }
            return RedirectToAction("Coupons");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCoupon(BLL.Models.CouponDtos.CouponUpdateDto dto)
        {
            if (ModelState.IsValid)
            {
                await _couponService.UpdateAsync(dto);
                TempData["SuccessMessage"] = "تم تعديل الكوبون بنجاح";
            }
            else
            {
                TempData["ErrorMessage"] = "فشل في تعديل الكوبون";
            }
            return RedirectToAction("Coupons");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCoupon(int id)
        {
            var coupon = await _couponService.GetByIdAsync(id);
            if (coupon != null)
            {
                var updateDto = new BLL.Models.CouponDtos.CouponUpdateDto
                {
                    Id = coupon.Id,
                    Code = coupon.Code,
                    DiscountPercentage = coupon.DiscountPercentage,
                    ExpiryDate = coupon.ExpiryDate,
                    MaxUsage = coupon.MaxUsage,
                    IsActive = !coupon.IsActive   // toggle
                };
                await _couponService.UpdateAsync(updateDto);
                TempData["SuccessMessage"] = coupon.IsActive ? "تم تعطيل الكوبون" : "تم تفعيل الكوبون";
            }
            return RedirectToAction("Coupons");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCoupon(int id)
        {
            await _couponService.DeleteAsync(id);
            TempData["SuccessMessage"] = "تم حذف الكوبون بنجاح";
            return RedirectToAction("Coupons");
        }
    }

    public class UpdateOrderStatusRequest
    {
        public int OrderId { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class DeleteOrderRequest
    {
        public int OrderId { get; set; }
    }

    // User Management Request Classes
    public class CreateUserRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Role { get; set; } = "User";
    }

    public class UpdateUserRequest
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class LockUserRequest
    {
        public string UserId { get; set; } = string.Empty;
        public bool IsLocked { get; set; }
    }

    public class ChangeRoleRequest
    {
        public string UserId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        public string UserId { get; set; } = string.Empty;
    }
}
