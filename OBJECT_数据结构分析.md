# OBJECT 数据结构分析

## 概述
从 `.zone` 文件转换为 JSON 后，`objects` 数组包含场景中所有对象的定义和实例信息。

## 数据结构层级

### 顶层结构
```json
{
  "header": { ... },          // 文件头信息
  "objects": [ ... ]          // 对象数组
}
```

### OBJECT 元素结构
每个 object 定义包含：

```typescript
{
  actorDefinition: string,      // Actor 定义文件路径（.adr 文件）
  renderDistance: number,       // 渲染距离
  instances: [ ... ]            // 该对象的所有实例数组
}
```

### Instance（实例）结构

根据 zone 版本不同，instance 的结构有两种：

#### 版本 4（2016 H1Z1）- Zone 4
```typescript
{
  position: [x, y, z, w],       // 位置 (4维向量)
  rotation: [w, x, y, z],      // 旋转 (四元数)
  scale: [x, y, z, w],         // 缩放 (4维向量)
  id: number,                  // 实例唯一ID
  unknownByte1: number,        // 未知字节数据
  unknownFloat1: number,       // 未知浮点数1
  unkData1: string,            // 未知数据1 (十六进制字符串)
  unkData1: string,            // 未知数据2 (十六进制字符串)
  unknownFloat2: number        // 未知浮点数2
}
```

#### 版本 5（2018 H1Z1）- Zone 5
```typescript
{
  position: [x, y, z, w],       // 位置 (4维向量)
  rotation: [w, x, y, z],      // 旋转 (四元数)
  scale: [x, y, z, w],         // 缩放 (4维向量)
  id: number,                  // 实例唯一ID
  unknownFloat1: number,      // 未知浮点数1
  unknownByte12: number,       // 未知字节数据
  uintPairs: [                 // 整数字段对数组
    { key: number, value: number },
    ...
  ],
  floatPairs: [                // 浮点数字段对数组
    { key: number, value: number },
    ...
  ],
  unkDword1: number,           // 未知双字数据
  vectorPairs: [               // 向量字段对数组
    { key: number, value: [x, y, z, w] },
    ...
  ],
  unkData3: number,           // 未知数据3
  unknownData4: number        // 未知数据4
}
```

## 实际示例

### 示例 1: 路标对象
```json
{
  "actorDefinition": "Common_Props_Signs_OutoutBoundsSign01.adr",
  "renderDistance": 200,
  "instances": [
    {
      "position": [-3542.99, 183.66, -3612.74, 1],
      "rotation": [1.047, 0, 0, 0],
      "scale": [1, 1, 1, 1],
      "id": 4091684668,
      "unknownByte1": 0,
      "unknownFloat1": 1,
      "unkData1": "0x0000000000000000",
      "unknownFloat2": 0
    }
    // ... 更多的实例
  ]
}
```

### 示例 2: 铁丝网支柱
```json
{
  "actorDefinition": "Common_Props_BarbedWire_Posts.adr",
  "renderDistance": 200,
  "instances": [ ... ]
}
```

## 字段说明

### 核心字段

1. **actorDefinition** (string)
   - Actor 定义文件路径
   - 通常为 `.adr` 文件
   - 定义了该对象的模型、材质等属性

2. **renderDistance** (float)
   - 渲染距离
   - 控制对象可见的最大距离

3. **position** (float[4])
   - 世界空间中的位置 (x, y, z, w)
   - w 通常为 1.0

4. **rotation** (float[4])
   - 旋转四元数 (w, x, y, z)
   - 格式：俯仰角通常为第一个分量

5. **scale** (float[4])
   - 缩放向量 (x, y, z, w)
   - 通常为 [1, 1, 1, 1]

6. **id** (uint32)
   - 实例的唯一标识符
   - 用于游戏内部引用

### 未知字段

- `unknownByte1`: 未知的单字节数据
- `unknownFloat1/2`: 未知的浮点数数据
- `unkData1`: 未知的64位数据（以十六进制字符串表示）
- `uintPairs`: 键值对数组（版本5）
- `floatPairs`: 浮点数键值对数组（版本5）
- `vectorPairs`: 向量键值对数组（版本5）

## 统计信息

在 Z1.json 文件中：
- 对象类型总数：980 个不同的 actorDefinition
- 总实例数：取决于每个对象的 instances 数量
- 常见对象可能包含数百个实例

## 数据用途

这些 OBJECT 数据用于在游戏中：
1. 放置静态对象（建筑物、道具等）
2. 定义对象的位置、旋转、缩放
3. 控制渲染距离和优化性能
4. 通过 ID 系统进行对象引用和管理
