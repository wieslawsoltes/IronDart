// person.dart - Classes with constructors and methods

class Person {
  final String firstName;
  final String lastName;
  final int age;
  final String? email;
  
  Person({
    required this.firstName,
    required this.lastName,
    required this.age,
    this.email,
  });
  
  // Named constructor
  Person.anonymous() 
      : firstName = 'Anonymous',
        lastName = 'User',
        age = 0,
        email = null;
  
  // Factory constructor
  factory Person.fromMap(Map<String, dynamic> map) {
    return Person(
      firstName: map['firstName'] as String,
      lastName: map['lastName'] as String,
      age: map['age'] as int,
      email: map['email'] as String?,
    );
  }
  
  String get fullName => '$firstName $lastName';
  
  bool get isAdult => age >= 18;
  
  String greet([String greeting = 'Hello']) {
    return '$greeting, I am $fullName!';
  }
  
  Map<String, dynamic> toMap() {
    return {
      'firstName': firstName,
      'lastName': lastName,
      'age': age,
      'email': email,
    };
  }
  
  @override
  String toString() {
    return 'Person(name: $fullName, age: $age, email: ${email ?? "N/A"})';
  }
}

class Employee extends Person {
  final String department;
  final double salary;
  
  Employee({
    required super.firstName,
    required super.lastName,
    required super.age,
    super.email,
    required this.department,
    required this.salary,
  });
  
  String get jobInfo => '$fullName works in $department';
  
  @override
  String toString() {
    return 'Employee(${super.toString()}, department: $department)';
  }
}

// Top-level functions for creating instances
Person createPerson(String firstName, String lastName, int age) {
  return Person(firstName: firstName, lastName: lastName, age: age);
}

Employee createEmployee(
    String firstName, String lastName, int age, String department, double salary) {
  return Employee(
    firstName: firstName,
    lastName: lastName,
    age: age,
    department: department,
    salary: salary,
  );
}

void main() {
  print('=== Person Demo ===');
  
  var person = Person(
    firstName: 'John',
    lastName: 'Doe',
    age: 30,
    email: 'john@example.com',
  );
  
  print(person);
  print('Full name: ${person.fullName}');
  print('Is adult: ${person.isAdult}');
  print('Greeting: ${person.greet()}');
  print('Custom greeting: ${person.greet("Hi")}');
  
  print('\n=== Anonymous Person ===');
  var anon = Person.anonymous();
  print(anon);
  
  print('\n=== Person from Map ===');
  var fromMap = Person.fromMap({
    'firstName': 'Jane',
    'lastName': 'Smith',
    'age': 25,
    'email': null,
  });
  print(fromMap);
  print('To map: ${fromMap.toMap()}');
  
  print('\n=== Employee Demo ===');
  var employee = Employee(
    firstName: 'Alice',
    lastName: 'Johnson',
    age: 35,
    email: 'alice@company.com',
    department: 'Engineering',
    salary: 75000.0,
  );
  
  print(employee);
  print('Job info: ${employee.jobInfo}');
}
