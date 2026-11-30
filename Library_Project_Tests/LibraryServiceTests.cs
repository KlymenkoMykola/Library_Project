using Library_Project.Model;
using Library_Project.Services;
using Library_Project.Services.Interfaces;
using Library_Project.Services;
using Moq;

namespace Library_Project_Tests
{
   public class LibraryServiceTests
   {
      private const string DEFAULT_TITLE = "Clean Code";
      private const string UNAVAILABLE_TITLE = "Design Patterns";
      private const string UNKNOWN_TITLE = "Unknown Book";

      private readonly Mock<IBookRepository> _repoMock;
      private readonly Mock<IMemberService> _memberMock;
      private readonly Mock<INotificationService> _notifMock;
      private readonly LibraryService _service;

      public LibraryServiceTests()
      {
         _repoMock = new Mock<IBookRepository>();
         _memberMock = new Mock<IMemberService>();
         _notifMock = new Mock<INotificationService>();

         _service = new LibraryService(_repoMock.Object, _memberMock.Object, _notifMock.Object);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.AddBook"/> викидає <see cref="ArgumentException"/>,
      /// якщо назва книги є null, порожнім рядком або складається лише з пробілів.
      /// </summary>
      /// <param name="title">Невалідна назва книги.</param>
      /// <param name="copies">Кількість примірників для додавання.</param>
      [Theory]
      [InlineData(null, 1)]
      [InlineData("", 1)]
      [InlineData(" ", 1)]
      public void AddBook_EmptyOrNullTitle_ThrowsArgumentException(string title, int copies)
      {
         Assert.Throws<ArgumentException>(() => _service.AddBook(title, copies));
      }

      /// <summary>
      /// Перевіряє, що при додаванні примірників до вже існуючої книги кількість копій точно збільшується на передане значення.
      /// </summary>
      [Fact]
      public void AddBook_ExistingBook_IncreasesCopiesCount()
      {
         var existingBook = new Book { Title = DEFAULT_TITLE, Copies = 1 };
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(existingBook);

         _service.AddBook(DEFAULT_TITLE, 1);

         Assert.Equal(2, existingBook.Copies);
      }

      /// <summary>
      /// Перевіряє, що при додаванні нової книги у репозиторій зберігається об'єкт із відповідною назвою та кількістю примірників.
      /// </summary>
      [Fact]
      public void AddBook_NewBook_SavesBookWithExpectedTitleAndCopies()
      {
         var copiesToAdd = 4;
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns((Book)null!);

         _service.AddBook(DEFAULT_TITLE, copiesToAdd);

         _repoMock.Verify(
             r => r.SaveBook(It.Is<Book>(b => b.Title == DEFAULT_TITLE && b.Copies == copiesToAdd)),
             Times.Once);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.BorrowBook"/> викидає <see cref="InvalidOperationException"/>,
      /// якщо користувач із вказаним ідентифікатором не є валідним читачем.
      /// </summary>
      [Fact]
      public void BorrowBook_InvalidMember_ThrowsInvalidOperationException()
      {
         var invalidMemberId = 99;
         _memberMock.Setup(m => m.IsValidMember(invalidMemberId)).Returns(false);

         Assert.Throws<InvalidOperationException>(() => _service.BorrowBook(invalidMemberId, DEFAULT_TITLE));
      }

      /// <summary>
      /// Перевіряє, що при успішній видачі книги кількість доступних примірників змінюється відносно початкового значення.
      /// </summary>
      [Fact]
      public void BorrowBook_AvailableBook_DecreasesCopiesFromInitialValue()
      {
         int initialCopies = 3;
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = initialCopies };

         _memberMock.Setup(m => m.IsValidMember(memberId)).Returns(true);
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         _service.BorrowBook(memberId, DEFAULT_TITLE);

         Assert.NotEqual(initialCopies, book.Copies);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.BorrowBook"/> повертає true,
      /// якщо читач валідний і в бібліотеці є доступні примірники книги.
      /// </summary>
      [Fact]
      public void BorrowBook_ValidMemberAndAvailableBook_ReturnsTrue()
      {
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = 2 };

         _memberMock.Setup(m => m.IsValidMember(memberId)).Returns(true);
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         var result = _service.BorrowBook(memberId, DEFAULT_TITLE);

         Assert.True(result);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.BorrowBook"/> повертає false,
      /// якщо кількість примірників книги дорівнює нулю.
      /// </summary>
      [Fact]
      public void BorrowBook_OutOfStockBook_ReturnsFalse()
      {
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = 0 };

         _memberMock.Setup(m => m.IsValidMember(memberId)).Returns(true);
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         var result = _service.BorrowBook(memberId, DEFAULT_TITLE);

         Assert.False(result);
      }

      /// <summary>
      /// Перевіряє, що при успішній видачі книги сервіс сповіщень викликається рівно один раз.
      /// </summary>
      [Fact]
      public void BorrowBook_SuccessfulBorrow_CallsNotifyBorrowExactlyOnce()
      {
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = 2 };

         _memberMock.Setup(m => m.IsValidMember(memberId)).Returns(true);
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         _service.BorrowBook(memberId, DEFAULT_TITLE);

         _notifMock.Verify(n => n.NotifyBorrow(memberId, DEFAULT_TITLE), Times.Exactly(1));
      }

      /// <summary>
      /// Перевіряє, що при спробі взяти неіснуючу книгу сповіщення про видачу не надсилається для жодних параметрів.
      /// </summary>
      [Fact]
      public void BorrowBook_BookNotFound_NeverSendsBorrowNotification()
      {
         var memberId = 1;
         _memberMock.Setup(m => m.IsValidMember(memberId)).Returns(true);
         _repoMock.Setup(r => r.FindBook(It.IsAny<string>())).Returns((Book)null!);

         _service.BorrowBook(memberId, UNKNOWN_TITLE);

         _notifMock.Verify(n => n.NotifyBorrow(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
      }

      /// <summary>
      /// Перевіряє, що при поверненні існуючої книги викликається метод збереження оновленого стану книги в репозиторії.
      /// </summary>
      [Fact]
      public void ReturnBook_ExistingBook_CallsSaveBook()
      {
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = 1 };
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         _service.ReturnBook(memberId, DEFAULT_TITLE);

         _repoMock.Verify(r => r.SaveBook(book));
      }

      /// <summary>
      /// Перевіряє, що при спробі повернути неіснуючу книгу метод збереження в репозиторії жодного разу не викликається.
      /// </summary>
      [Fact]
      public void ReturnBook_NonExistentBook_NeverCallsSaveBook()
      {
         var memberId = 1;
         _repoMock.Setup(r => r.FindBook(UNKNOWN_TITLE)).Returns((Book)null!);

         _service.ReturnBook(memberId, UNKNOWN_TITLE);

         _repoMock.Verify(r => r.SaveBook(It.IsAny<Book>()), Times.Never);
      }

      /// <summary>
      /// Перевіряє, що при успішному поверненні книги сервіс сповіщень викликається щонайменше один раз.
      /// </summary>
      [Fact]
      public void ReturnBook_SuccessfulReturn_CallsNotifyReturnAtLeastOnce()
      {
         var memberId = 1;
         var book = new Book { Title = DEFAULT_TITLE, Copies = 1 };
         _repoMock.Setup(r => r.FindBook(DEFAULT_TITLE)).Returns(book);

         _service.ReturnBook(memberId, DEFAULT_TITLE);

         _notifMock.Verify(n => n.NotifyReturn(memberId, DEFAULT_TITLE), Times.AtLeastOnce);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.GetAvailableBooks"/> завжди повертає ініціалізований список, а не null.
      /// </summary>
      [Fact]
      public void GetAvailableBooks_WhenCalled_ReturnsNotNullList()
      {
         _repoMock.Setup(r => r.GetAllBooks()).Returns(new List<Book>());

         var result = _service.GetAvailableBooks();

         Assert.NotNull(result);
      }

      /// <summary>
      /// Перевіряє, що книга з нульовою кількістю примірників відсутня (повертає null при пошуку) у списку доступних книг.
      /// </summary>
      [Fact]
      public void GetAvailableBooks_BookWithZeroCopies_ExcludesUnavailableBook()
      {
         var books = new List<Book>
            {
                new Book { Title = DEFAULT_TITLE, Copies = 2 },
                new Book { Title = UNAVAILABLE_TITLE, Copies = 0 }
            };
         _repoMock.Setup(r => r.GetAllBooks()).Returns(books);

         var result = _service.GetAvailableBooks();

         Assert.Null(result.FirstOrDefault(b => b.Title == UNAVAILABLE_TITLE));
      }

      /// <summary>
      /// Перевіряє, що повернута колекція доступних книг містить книгу з додатною кількістю примірників.
      /// </summary>
      [Fact]
      public void GetAvailableBooks_BooksWithPositiveCopies_ContainsAvailableBook()
      {
         var availableBook = new Book { Title = DEFAULT_TITLE, Copies = 3 };
         _repoMock.Setup(r => r.GetAllBooks()).Returns(new List<Book> { availableBook });

         var result = _service.GetAvailableBooks();

         Assert.Contains(availableBook, result);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.GetAvailableBooks"/> повертає порожню колекцію,
      /// якщо жодна книга не має доступних примірників.
      /// </summary>
      [Fact]
      public void GetAvailableBooks_AllBooksOutOfStock_ReturnsEmptyCollection()
      {
         var books = new List<Book>
            {
                new Book { Title = DEFAULT_TITLE, Copies = 0 },
                new Book { Title = UNAVAILABLE_TITLE, Copies = 0 }
            };
         _repoMock.Setup(r => r.GetAllBooks()).Returns(books);

         var result = _service.GetAvailableBooks();

         Assert.Empty(result);
      }

      /// <summary>
      /// Перевіряє, що метод <see cref="LibraryService.GetAvailableBooks"/> повертає непорожню колекцію,
      /// коли в бібліотеці є хоча б одна книга в наявності.
      /// </summary>
      [Fact]
      public void GetAvailableBooks_AtLeastOneBookInStock_ReturnsNotEmptyCollection()
      {
         var books = new List<Book>
            {
                new Book { Title = DEFAULT_TITLE, Copies = 1 }
            };
         _repoMock.Setup(r => r.GetAllBooks()).Returns(books);

         var result = _service.GetAvailableBooks();

         Assert.NotEmpty(result);
      }
   }
}
