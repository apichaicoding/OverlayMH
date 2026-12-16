<p align="center">
  <img src="docs/images/joanhunter-icon.png" alt="JoanHunter App Icon" width="160">
</p>

<h1 align="center">JoanHunter</h1>

<p align="center">
  A lightweight live overlay for Monster Hunter World: Iceborne
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Version-1.0.0-blue">
  <img src="https://img.shields.io/badge/Platform-Windows%20x64-0078D6">
  <img src="https://img.shields.io/badge/Framework-.NET%2010-512BD4">
</p>

# JoanHunter

**A lightweight live overlay for Monster Hunter World: Iceborne**

JoanHunter เป็นโปรแกรม Overlay สำหรับเกม Monster Hunter World: Iceborne (Steam) ที่พัฒนาขึ้นเพื่อแสดงข้อมูลระหว่างเล่นเกมผ่านหน้าต่างแสดงผลแบบ Real-time โดยได้รับแรงบันดาลใจและอ้างอิงแนวทางการแสดงผลจาก HunterPie

เป้าหมายคือสร้างหน้าต่างแสดงผลที่เรียบง่าย อ่านง่าย และแสดงเฉพาะข้อมูลสำคัญที่ต้องการดูระหว่างการล่า

## Main Features

JoanHunter เน้นการแสดงผลเพียง 3 ส่วนหลัก

### 1. Monster

- แสดงข้อมูลมอนสเตอร์ที่ตรวจพบในเกม
- แสดงชื่อและไอคอนมอนสเตอร์
- แสดง HP ปัจจุบันและ HP สูงสุด
- แสดงแถบพลังชีวิต
- แสดงข้อมูลขนาดและ Crown ของมอนสเตอร์

### 2. Hunter

- แสดงข้อมูล Hunter ในปาร์ตี้
- รองรับ Hunter สูงสุด 4 คน
- แสดง Damage แยกตาม Hunter
- แสดง DPS แยกตาม Hunter

### 3. Graph

- แสดงกราฟ Damage / DPS ของ Hunter
- แยกข้อมูลตาม Hunter แต่ละคน
- ใช้สีแยก Hunter เพื่อให้อ่านข้อมูลได้ง่าย

## Design Concept

- Minimal Live Overlay
- เน้นข้อมูล Monster / Hunter / Graph
- ออกแบบให้ดูข้อมูลได้สะดวกขณะเล่นเกม
- อ้างอิงแนวคิดการแสดงผลจาก HunterPie
- พัฒนาเป็นโปรเจกต์อิสระ ไม่ใช่ส่วนหนึ่งของ HunterPie

## Requirements

- Windows 10 / Windows 11 (64-bit)
- Monster Hunter World: Iceborne (Steam)

JoanHunter v1.0.0 เป็น Windows x64 Self-contained build ไม่จำเป็นต้องติดตั้ง .NET Runtime เพิ่มเติม

## Installation

1. ดาวน์โหลด `JoanHunter-v1.0.0-win-x64.zip` จาก GitHub Releases
2. แตกไฟล์ ZIP ไปยังโฟลเดอร์ที่ต้องการ
3. เปิด `JoanHunter.App.exe`
4. เปิดเกม Monster Hunter World
5. JoanHunter จะตรวจจับเกมและแสดงข้อมูลเมื่อพบข้อมูลที่รองรับ

## Technology

- C#
- .NET 10
- WPF
- Windows Process Memory Reading

## Credits

- Inspired by [HunterPie](https://github.com/Haato3o/HunterPie)
- Monster Hunter World: Iceborne is developed and published by CAPCOM.

## Disclaimer

JoanHunter is an independent fan-made project and is not affiliated with, endorsed by, or sponsored by CAPCOM or HunterPie.

This project is intended for displaying game information. It reads game process memory in read-only mode.

## Version

**JoanHunter v1.0.0**
