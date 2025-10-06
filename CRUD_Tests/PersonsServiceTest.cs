using AutoFixture;
using Entities;
using EntityFrameworkCoreMock;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepositoryContracts;
using ServiceContracts;
using ServiceContracts.DTO;
using ServiceContracts.Enums;
using Services;
using System.Diagnostics.Contracts;
using System.Linq.Expressions;
using System.Security.Cryptography.X509Certificates;
using Xunit.Abstractions;

namespace CRUD_Tests
{
    public class PersonsServiceTest
    {
        private readonly IPersonsService _personsService;
        private readonly IFixture _fixture;
        private readonly ITestOutputHelper _testOutputHelper;               //Used to show output in the Test window in VS

        private readonly Mock<IPersonsRepository> _personsRepositoryMock;   //Used to Mock repository   
        private readonly IPersonsRepository _personsRepository;             //Used to Mock repository
        

        public PersonsServiceTest(ITestOutputHelper testOutput)
        {
            _fixture = new Fixture();
            _testOutputHelper = testOutput;

            #region Mock repository
            _personsRepositoryMock = new Mock<IPersonsRepository>();
            _personsRepository=_personsRepositoryMock.Object;
            #endregion

            _personsService = new PersonsService(_personsRepository, NullLogger<PersonsService>.Instance);
        }

        #region TEST AddPerson()

        //When we supply null value as PersonAddRequest, it should throw ArgumentNullException
        [Fact]
        public async Task AddPerson_NullPerson_ToBeArgumentNullException()
        {
            // Arrange
            PersonAddRequest? personAddRequest = null;

            // Act
            Func<Task> action = async() => await _personsService.AddPerson(personAddRequest);
            
            //Assert
            await action.Should().ThrowAsync<ArgumentNullException>();
        }

        //When we supply null value as PersonName, it should throw an ArgumentException
        [Fact]
        public async Task AddPerson_PersonNameIsNull_ToBeArgumentException()
        {
            // Arrange
            PersonAddRequest? personAddRequest = _fixture.Build<PersonAddRequest>().With(p => p.PersonName, null as string).Create();

            Person person = personAddRequest.ToPerson();

            //When PersonsRepository.AddPerson is called, it has to return the same person  object.
            _personsRepositoryMock.Setup(p => p.AddPerson(It.IsAny<Person>())).ReturnsAsync(person);
            

            //Act
            Func<Task> action = async () => await _personsService.AddPerson(personAddRequest);

            //Assert
            await action.Should().ThrowAsync<ArgumentException>();

        }

        //When we supply proper person details, it should insert the person into the list and return the PersonResponse with the newly generated PersonID
        [Fact]
        public async Task AddPerson_FullPersonsDetails_ToBeSuccessful()
        {
            // Arrange
            PersonAddRequest? personAddRequest = _fixture.Build<PersonAddRequest>().With(p => p.Email, "test@gmail.com").Create();


            Person person = personAddRequest.ToPerson();
            PersonResponse person_response_expected = person.ToPersonResponse();
            //If we supply any argument value to the AddPersonmethod, it should return the same return value
            _personsRepositoryMock.Setup(repo => repo.AddPerson(It.IsAny<Person>())).ReturnsAsync(person);                       //Mocking repository

            // Act
            PersonResponse personResponse_from_add = await _personsService.AddPerson(personAddRequest);
            person_response_expected.PersonID = personResponse_from_add.PersonID;

            //Assert
            personResponse_from_add.PersonID.Should().NotBe(Guid.Empty);
            personResponse_from_add.Should().Be(person_response_expected);
        }

        #endregion

        #region TEST GetPersonByPersonID()
        //If we supply null as PersonID, it should return null as PersonResponse
        [Fact]
        public async Task GetPersonByPersonID_NullPersonID_ToBeNull()
        {
            //Arrange
            Guid? personID = null;

            //Act
            PersonResponse? person_response_from_get = await _personsService.GetPersonByPersonID(personID);

            //Assert
            person_response_from_get.Should().BeNull();
        }

        //If we supply a valid person id, it should return the valid person details as PersonResponse object
        [Fact]
        public async Task GetPersonByPersonID_WithPersonID_ToBeSuccessful()
        {
            //Arrange
            Person person = _fixture.Build<Person>().With(p => p.Email, "test@gmail.com").With(p => p.Country, null as Country).Create();
            PersonResponse person_response_expected = person.ToPersonResponse();
            _personsRepositoryMock.Setup(p => p.GetPersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(person);
            
            
            //Act
            PersonResponse? person_response_from_get = await _personsService.GetPersonByPersonID(person.PersonID);

            //Assert
            person_response_from_get.Should().Be(person_response_expected);
        }


        #endregion

        #region TEST GetAllPersons()
        //The GetALlPersons() should return empty list by default

        [Fact]
        public async Task GetAllPersons_ToBeEmptyList()
        {
            //Arrange
            _personsRepositoryMock.Setup(p => p.GetAllPersons()).ReturnsAsync(new List<Person>());

            //Act
            List<PersonResponse> persons_from_get = await _personsService.GetAllPersons();

            //Assert
            persons_from_get.Should().BeEmpty();
        }
        
        //First, we will add a few persons, and then when we call GetAllPersons(), it should return the same persons that were added 
        [Fact]
        public async Task GetAllPersons_WithFewPersons_ToBeSuccessful()
        {
            List<Person> persons = new List<Person>
            {
                _fixture.Build<Person>().With(p => p.Email, "e1@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e2@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e3@gmail.com").With(p => p.Country, null as Country)
                    .Create()
            };

            List<PersonResponse> person_response_list_expected = persons.Select(p => p.ToPersonResponse()).ToList();


            //print person_response_list_from_add
            _testOutputHelper.WriteLine("Expected:");
            foreach (PersonResponse person_response_from_add in person_response_list_expected)
            {
                _testOutputHelper.WriteLine(person_response_from_add.ToString());
            }
            
            _personsRepositoryMock.Setup(p => p.GetAllPersons()).ReturnsAsync(persons);

            //Act
            List<PersonResponse> persons_list_from_get = await _personsService.GetAllPersons();


            //print persons_response_list_from_get
            _testOutputHelper.WriteLine("Actual:");
            foreach (PersonResponse person_response_from_get in persons_list_from_get)
            {
                _testOutputHelper.WriteLine(person_response_from_get.ToString());
            }

            //Assert
            persons_list_from_get.Should().BeEquivalentTo(person_response_list_expected);
        }

        #endregion

        #region TEST GetFilteredPersons
        //If search text is empty and search by is 'PersonName', it should return all persons
        [Fact]
        public async Task GetFilteredPersons_WithEmptySearchText_ToBeSuccessful()
        {
            //Arrange
            List<Person> persons = new List<Person>
            {
                _fixture.Build<Person>().With(p => p.Email, "e1@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e2@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e3@gmail.com").With(p => p.Country, null as Country)
                    .Create()
            };

            List<PersonResponse> person_response_list_expected = persons.Select(p => p.ToPersonResponse()).ToList();

            //print person_response_list_from_add
            _testOutputHelper.WriteLine("Expected:");
            foreach (PersonResponse person_response_from_add in person_response_list_expected)
            {
                _testOutputHelper.WriteLine(person_response_from_add.ToString());
            }

            _personsRepositoryMock.Setup(p => p.GetFilteredPersons(It.IsAny<Expression<Func<Person, bool>>>()))
                .ReturnsAsync(persons);

            //Act

            List<PersonResponse> persons_list_from_search =
                await _personsService.GetFilteredPersons(nameof(Person.PersonName), "");


            //print persons_response_list_from_get
            _testOutputHelper.WriteLine("Actual:");
            foreach (PersonResponse person_response_from_get in persons_list_from_search)
            {
                _testOutputHelper.WriteLine(person_response_from_get.ToString());
            }

            //Assert
            persons_list_from_search.Should().BeEquivalentTo(person_response_list_expected);
        }


        //Search based on person name with a search string. It should return the matching persons
        [Fact]
        public async Task GetFilteredPersons_SearchByPersonName_ToBeSuccessful()
        {
            //Arrange
            List<Person> persons = new List<Person>
            {
                _fixture.Build<Person>().With(p => p.Email, "e1@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e2@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e3@gmail.com").With(p => p.Country, null as Country)
                    .Create()
            };

            List<PersonResponse> person_response_list_expected = persons.Select(p => p.ToPersonResponse()).ToList();

            //print person_response_list_from_add
            _testOutputHelper.WriteLine("Expected:");
            foreach (PersonResponse person_response_from_add in person_response_list_expected)
            {
                _testOutputHelper.WriteLine(person_response_from_add.ToString());
            }

            _personsRepositoryMock.Setup(p => p.GetFilteredPersons(It.IsAny<Expression<Func<Person, bool>>>()))
                .ReturnsAsync(persons);

            //Act

            List<PersonResponse> persons_list_from_search =
                await _personsService.GetFilteredPersons(nameof(Person.PersonName), "sa");


            //print persons_response_list_from_get
            _testOutputHelper.WriteLine("Actual:");
            foreach (PersonResponse person_response_from_get in persons_list_from_search)
            {
                _testOutputHelper.WriteLine(person_response_from_get.ToString());
            }

            //Assert
            persons_list_from_search.Should().BeEquivalentTo(person_response_list_expected);
        }
        #endregion

        #region GetSortedPersons

        //When we sort based on PersonName in DESC, it should return person list in descending on PersonName
        [Fact]
        public async Task GetSortedPersons_ToBeSuccessful()
        {
            //Arrange
            List<Person> persons = new List<Person>
            {
                _fixture.Build<Person>().With(p => p.Email, "e1@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e2@gmail.com").With(p => p.Country, null as Country)
                    .Create(),
                _fixture.Build<Person>().With(p => p.Email, "e3@gmail.com").With(p => p.Country, null as Country)
                    .Create()
            };

            List<PersonResponse> person_response_list_expected = persons.Select(p => p.ToPersonResponse()).ToList();


            _personsRepositoryMock.Setup(repo => repo.GetAllPersons()).ReturnsAsync(persons);

            

            //print person_response_list_from_add
            _testOutputHelper.WriteLine("Expected:");
            foreach (PersonResponse person_response_from_add in person_response_list_expected)
                _testOutputHelper.WriteLine(person_response_from_add.ToString());
            

            List<PersonResponse> allPersons = await _personsService.GetAllPersons();
            
            
            
            //Act
            List<PersonResponse> persons_list_from_sort =
                await _personsService.GetSortedPersons(allPersons,nameof(Person.PersonName), SortOrderOptions.DESC);


            //print persons_response_list_from_get
            _testOutputHelper.WriteLine("Actual:");
            foreach (PersonResponse person_response_from_get in persons_list_from_sort)
            {
                _testOutputHelper.WriteLine(person_response_from_get.ToString());
            }

            //Assert
            persons_list_from_sort.Should().BeInDescendingOrder(p => p.PersonName);
        }
        #endregion

        #region TEST UpdatePerson()

        //When we supply null as PersonUpdateRequest, it should throw ArgumentNullException
        [Fact]
        public async Task UpdatePerson_NullPerson_ToBeArgumentNullException()
        {
            //Arrange
            PersonUpdateRequest? person_update_request = null;
            
            //Act
            Func<Task> action = async () => await _personsService.UpdatePerson(person_update_request);
            
            //Assert
            await action.Should().ThrowAsync<ArgumentNullException>();
        }

        //When we supply invalid personid, it should throw ArgumentException
        [Fact]
        public async Task UpdatePerson_InvalidPersonId_ToBeArgumentException()
        {
            //Arrange
            PersonUpdateRequest? person_update_request = _fixture.Build<PersonUpdateRequest>().Create();


            //Act
            Func<Task> action = async ()=> await _personsService.UpdatePerson(person_update_request);

            //Assert
            await action.Should().ThrowAsync<ArgumentException>();
        }

        //When person name is null or empty, it should throw ArgumentException
        [Fact]
        public async Task UpdatePerson_PersonNameIsNull_ToBeArgumentException()
        {
            //Arrange
            Person person = _fixture.Build<Person>().With(p=>p.Email, "alpha@gmail.com").With(p => p.PersonName, null as string).With(p => p.Gender, "Male")
                .With(p => p.Country, null as Country).Create();

            PersonResponse person_response_from_add = person.ToPersonResponse();

            PersonUpdateRequest person_update_request = person_response_from_add.ToPersonUpdateRequest();

            _personsRepositoryMock.Setup(repo => repo.GetPersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(person);

            //Act
            Func<Task> action = async()=> await _personsService.UpdatePerson(person_update_request);

            //Assert
            await action.Should().ThrowAsync<ArgumentException>();
        }

        //First, add a new person and then update the name & email
        [Fact]
        public async Task UpdatePerson_PersonFullDetails_ToBeSuccessful()
        {
            //Arrange
            
            Person person = _fixture.Build<Person>().With(p => p.Email, "e1@gmail.com").With(p => p.Country, null as Country).With(p=>p.Gender, "Male").Create();
            PersonResponse person_response_expected = person.ToPersonResponse();
            PersonUpdateRequest person_update_request = person_response_expected.ToPersonUpdateRequest();

            _personsRepositoryMock.Setup(repo => repo.UpdatePerson(It.IsAny<Person>())).ReturnsAsync(person);
            _personsRepositoryMock.Setup(repo=>repo.GetPersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(person);

            //Act
            PersonResponse person_response_from_update= await _personsService.UpdatePerson(person_update_request);

            //Assert
            person_response_from_update.Should().Be(person_response_expected);
        }
        #endregion

        #region TEST DeletePerson()

        //If you supply valid PersonID, it returns true
        [Fact]
        public async Task DeletePerson_ValidPersonID_ToBeSuccessful()
        {
            //Arrange
            Person person = _fixture.Build<Person>()
                .With(p => p.PersonName, "alpha")
                .With(p => p.Email, "beta@gmail.com")
                .With(p=> p.Country, null as Country)
                .With(p => p.Gender, "Male")
                .Create();

            _personsRepositoryMock.Setup(repo => repo.DeletePersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(true);
            _personsRepositoryMock.Setup(repo => repo.GetPersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(person);

            //Act
            bool isDeleted = await _personsService.DeletePerson(person.PersonID);

            //Assert
            Assert.True(isDeleted);
            isDeleted.Should().BeTrue();

        }


        //If you supply invalid PersonID, it returns false
        [Fact]
        public async Task DeletePerson_InvalidPersonID_ToBeFalse()
        {
            //Arrange
            _personsRepositoryMock.Setup(repo => repo.DeletePersonByPersonID(It.IsAny<Guid>())).ReturnsAsync(false);

            //Act
            bool isDeleted = await _personsService.DeletePerson(Guid.NewGuid());

            //Assert
            isDeleted.Should().BeFalse();

        }

        #endregion
    }
}
