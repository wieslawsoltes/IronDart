// calculator.dart - A simple calculator class example

class Calculator {
  int _result = 0;
  
  Calculator([int initial = 0]) {
    _result = initial;
  }
  
  int get result => _result;
  
  Calculator add(int value) {
    _result += value;
    return this;
  }
  
  Calculator subtract(int value) {
    _result -= value;
    return this;
  }
  
  Calculator multiply(int value) {
    _result *= value;
    return this;
  }
  
  Calculator divide(int value) {
    if (value == 0) {
      throw ArgumentError('Cannot divide by zero');
    }
    _result ~/= value;
    return this;
  }
  
  void reset([int value = 0]) {
    _result = value;
  }
  
  @override
  String toString() => 'Calculator(result: $_result)';
}

// Top-level function to create a calculator
Calculator createCalculator([int initial = 0]) {
  return Calculator(initial);
}

// Top-level function demonstrating the calculator
void demonstrateCalculator() {
  print('=== Calculator Demo ===');
  
  var calc = Calculator(10);
  print('Initial: ${calc.result}');
  
  calc.add(5);
  print('After +5: ${calc.result}');
  
  calc.multiply(2);
  print('After *2: ${calc.result}');
  
  calc.subtract(10);
  print('After -10: ${calc.result}');
  
  calc.divide(4);
  print('After /4: ${calc.result}');
  
  // Method chaining
  var chainResult = Calculator(100)
      .add(50)
      .subtract(30)
      .multiply(2)
      .divide(4)
      .result;
  print('Chained result: $chainResult');
}

void main() {
  demonstrateCalculator();
}
