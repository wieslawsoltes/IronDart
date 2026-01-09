import 'dart:io';
import 'dart:typed_data';

void main() {
  final bytes = File('hello.dill').readAsBytesSync();
  final length = bytes.length;
  print('File size: $length');
  
  // Read from end
  final data = ByteData.view(bytes.buffer);
  
  // Read component file size (last 4 bytes)
  final componentFileSize = data.getUint32(length - 4, Endian.big);
  print('Component file size: $componentFileSize');
  
  // Read library count (4 bytes before size)
  final libraryCount = data.getUint32(length - 8, Endian.big);
  print('Library count: $libraryCount');
  
  // Calculate number of fixed fields
  // The format is:
  // - 9 offset fields
  // - (libraryCount + 1) library offsets
  // - libraryCount field
  // - componentFileSizeInBytes field
  final numFields = 9 + (libraryCount + 1) + 2;
  print('Number of fields in index: $numFields');
  
  final indexStart = length - numFields * 4;
  print('Index starts at: $indexStart');
  
  // Read the offset fields
  var offset = indexStart;
  final binaryOffsetForSourceTable = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForConstantTable = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForConstantTableIndex = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForCanonicalNames = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForMetadataPayloads = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForMetadataMappings = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForStringTable = data.getUint32(offset, Endian.big); offset += 4;
  final binaryOffsetForStartOfComponentIndex = data.getUint32(offset, Endian.big); offset += 4;
  final mainMethodReference = data.getUint32(offset, Endian.big); offset += 4;
  
  print('');
  print('Offsets:');
  print('  binaryOffsetForSourceTable: $binaryOffsetForSourceTable');
  print('  binaryOffsetForConstantTable: $binaryOffsetForConstantTable');
  print('  binaryOffsetForConstantTableIndex: $binaryOffsetForConstantTableIndex');
  print('  binaryOffsetForCanonicalNames: $binaryOffsetForCanonicalNames');
  print('  binaryOffsetForMetadataPayloads: $binaryOffsetForMetadataPayloads');
  print('  binaryOffsetForMetadataMappings: $binaryOffsetForMetadataMappings');
  print('  binaryOffsetForStringTable: $binaryOffsetForStringTable');
  print('  binaryOffsetForStartOfComponentIndex: $binaryOffsetForStartOfComponentIndex');
  print('  mainMethodReference: $mainMethodReference');
  
  // Read library offsets
  print('');
  print('Library offsets:');
  for (int i = 0; i <= libraryCount; i++) {
    final libOffset = data.getUint32(offset, Endian.big); offset += 4;
    print('  Library $i: $libOffset');
  }
}
